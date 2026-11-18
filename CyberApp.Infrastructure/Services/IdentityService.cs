using CyberApp.Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CyberApp.Shared.DTO;
using CyberApp.ApplicationService.Exceptions;
//using CyberApp.ApplicationService.Interfaces.Services;
//using CyberApp.Infrastructure.Identity.Models;
//using CyberApp.Infrastructure.Identity.Options;
using CyberApp.Infrastructure.Persistence;
using CyberApp.ApplicationService.Options;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.DTO;

namespace CyberApp.Infrastructure.Identity.Services;

public class IdentityService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext,
    IOptions<JwtOptions> jwtOptions,
    IEmailService emailService
    ) : IIdentityService
{
    public async Task<bool> UserExistByIdAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        return user is not null;
    }
    public async Task<bool> UserExistByNameAsync(string username)
    {
        var user = await userManager.FindByNameAsync(username);
        return user is not null;
    }

    public async Task<bool> UserExistByEmailAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is not null;
    }

    public async Task SendForgotPasswordRequestAsync(ForgotPasswordDto forgotPasswordDto)
    {
        var user = await userManager.FindByEmailAsync(forgotPasswordDto.Email);

        if (user is not null)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);

            var queryParams = new Dictionary<string, string?>
            {
                { "resetToken", token },
                { "email", forgotPasswordDto.Email }
            };
            var callback = QueryHelpers.AddQueryString(forgotPasswordDto.CallbackUrl, queryParams);

            emailService.SendEmail(user.Email, "CyberAppUI - Password reset has been requested",
                $"""
					 <h1>CyberAppUI</h1>
					 <p>Here's your password reset link: <a href='{callback}'>click here</a>'.</p>
					 <p>If you didn't request this, please ignore this email.</p>
					 """); 
        }
    }

    public async Task<string> ResetPasswordAsync(ResetPasswordDto resetPasswordDto)
    {
        var user = await userManager.FindByEmailAsync(resetPasswordDto.Email);
        var result = "";

        if (user is not null)
            result = (await userManager.ResetPasswordAsync(user, resetPasswordDto.ResetCode, resetPasswordDto.NewPassword))
                .ToString();

        return result;
    }

    public async Task<string> VerifyEmailAsync(string email, string token)
    {
        var user = await userManager.FindByEmailAsync(email);
        var result = "";

        if (user is not null)
            result = (await userManager.ConfirmEmailAsync(user, token))
                .ToString();

        return result;
    }

    public async Task<string> CreateUserAsync(CreateUserDto createUserDto, string password, bool byAdmin = false)
    {
        var user = new ApplicationUser
        {
            UserName = createUserDto.UserName,
            Email = createUserDto.Email,
            EmailConfirmed = byAdmin,
            MustChangePassword = byAdmin,
            TemporaryPasswordExpiresAt = byAdmin ? DateTimeOffset.UtcNow.AddHours(24) : null
        };

        if (byAdmin)
        {
            var createResult = await userManager.CreateAsync(user); // manual creation to bypass rules
            if (!createResult.Succeeded)
                throw new BadRequestException(createResult.Errors.ToString());

            user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
            await userManager.UpdateAsync(user);

            createUserDto.TemporaryPassword = password;
            await SendTemporaryPassword(createUserDto);

            return createResult.ToString();
        }

        var result = await userManager.CreateAsync(user, password);

        if (result.Succeeded)
            await SendEmailVerificationCode(createUserDto);

        return result.ToString();
    }

    private async Task SendEmailVerificationCode(CreateUserDto userDto)
    {
        var user = await userManager.FindByEmailAsync(userDto.Email);

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user!);

        var queryParams = new Dictionary<string, string?>
        {
            { "verifyToken", token },
            { "email", user!.Email }
        };
        var callback = QueryHelpers.AddQueryString(userDto.CallbackUrl, queryParams);

        emailService.SendEmail(user.Email, "CyberApp - Email verification",
            $"""
     <h1>CyberApp</h1>
     <p>Here's your verification link: <a href='{callback}'>click here</a>'.</p>
     <p>If you didn't request this, please ignore this email.</p>
     """);
    }

    private async Task SendTemporaryPassword(CreateUserDto userDto)
    {
        var user = await userManager.FindByEmailAsync(userDto.Email);

        emailService.SendEmail(user.Email, "CyberApp - Registration by an Administrator",
            $"""
     <h1>CyberApp</h1>
     <p>Here's your temporary password: <u>{userDto.TemporaryPassword}</u>.</p>
     <p>After you log-in, you must change your password in 12h span, otherwise you'll need to reset your password.</p>
     <p>If you didn't request this, please ignore this email.</p>
     """);
    }
    

    public async Task AddUserToRoleAsync(string username, string role)
    {
        var user = await userManager.FindByNameAsync(username);
        if (user is null)
            throw new KeyNotFoundException("User not found");

        await userManager.AddToRoleAsync(user, role);
    }

    public async Task<string> LoginAsync(string email, string password)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null || !await userManager.CheckPasswordAsync(user, password))
            return "fail";

        if (user.MustChangePassword && user.TemporaryPasswordExpiresAt is not null)
        {
            if (DateTime.UtcNow > user.TemporaryPasswordExpiresAt)
                return "tempExpired";
            else
                user.TemporaryPasswordExpiresAt = DateTimeOffset.MinValue; //onetime
        }

        var roles = await userManager.GetRolesAsync(user);

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtOptions.Value.SecretKey!));

        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        List<Claim> claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email!),
            new Claim(JwtRegisteredClaimNames.Sid, Guid.NewGuid().ToString("N")),
            new Claim("username", user.UserName!),
            ..roles.Select(role => new Claim(ClaimTypes.Role, role))
        ];

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.Now.AddMinutes(jwtOptions.Value.ExpirationInMinutes),
            SigningCredentials = credentials,
            Issuer = jwtOptions.Value.Issuer,
            Audience = jwtOptions.Value.Audience
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var accessToken = tokenHandler.CreateToken(tokenDescriptor);

        var tokenString = tokenHandler.WriteToken(accessToken);
        return tokenString;
    }

    public async Task ChangeUserPassword(string email, string oldPassword, string newPassword)
    {
        var user = await userManager.FindByEmailAsync(email)
                ?? throw new KeyNotFoundException("User not found.");

        var result = await userManager.ChangePasswordAsync(user, oldPassword, newPassword);

        user.MustChangePassword = false;
        user.TemporaryPasswordExpiresAt = DateTimeOffset.MinValue;

        await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            var errorMessages = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to change password: {errorMessages}");
        }
    }

    //public async Task<OwnerDto> GetOwnerById(string id)
    //{
    //    var owner = await userManager.FindByIdAsync(id);

    //    if (owner is null)
    //        throw new NotFoundException($"User with id:{id} not found.");

    //    return new OwnerDto
    //    {
    //        Id = owner.Id,
    //        Username = $"{owner.Username}",
    //        Email = owner.Email
    //    };
    //}

    //public async Task<IEnumerable<UserDto>> GetAllUsers()
    //{
    //    return await userManager.Users
    //            .Join(dbContext.UserRoles,
    //                user => user.Id,
    //                userRole => userRole.UserId,
    //                (user, userRole) => new { user, userRole })
    //            .Join(dbContext.Roles,
    //                ur => ur.userRole.RoleId,
    //                role => role.Id,
    //                (ur, role) => new { ur.user, role })
    //            .Select(u => new UserDto
    //            {
    //                Id = u.user.Id,
    //                Username = u.user.UserName,
    //                Email = u.user.Email,
    //            })
    //            .ToListAsync();
    //}

    public async Task<string> GetUserRole(string id)
    {
        var user = await userManager.Users
                .Join(dbContext.UserRoles,
                    user => user.Id,
                    userRole => userRole.UserId,
                    (user, userRole) => new { user, userRole })
                .Join(dbContext.Roles,
                    ur => ur.userRole.RoleId,
                    role => role.Id,
                    (ur, role) => new { ur.user, role })
                .FirstOrDefaultAsync(u => u.user.Id == id);

        return user.role.Name;
    }

    public async Task<UserDto?> GetUserByEmail(string email)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
            throw new KeyNotFoundException("Invalid username or password.");

        return new UserDto()
        {
            Id = user.Id,
            Email = user.Email,
            Username = user.UserName,
            LoginExpiration = user.TemporaryPasswordExpiresAt
        };
    }

    public async Task<List<UserDto>> GetAllRoleUsersAsync(string roleName)
    {
        var resultUsers = new List<UserDto>();
        var identityUsers = await userManager.GetUsersInRoleAsync(roleName);

        foreach (var identityUser in identityUsers)
        {
            resultUsers.Add(new UserDto()
            {
                Id = identityUser.Id,
                Email = identityUser.Email,
                Username = identityUser.UserName
            });
        }

        return resultUsers;
    }
}
