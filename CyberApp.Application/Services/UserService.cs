using CyberApp.ApplicationService.Helpers;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Shared.Claims;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Enums;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CyberApp.ApplicationService.Services;

public class UserService(
    //IUserRepository userRepository,
    //ICryptographicService cryptographicService,
    ILoginLogService loginLogService,
    IClientAuditContext clientContext,
    //PasswordResetTokenService passResetService,
    IEmailService emailService,
    IUnitOfWork unitOfWork) : IUserService
{

    private bool IsValidPassword(string providedPassword, string storedHashedPassword)
        => cryptographicService.VerifyHmacSha256(providedPassword, storedHashedPassword);


    public async Task<string> LoginAsync(string login, string password)
    {
        var user = await userRepository.GetUserByUsername(login);

        var today = DateTime.Now;

        var auditLog = new LoginLogDto()
        {
            Date = new DateOnly(today.Year, today.Month, today.Day),
            Time = new TimeOnly(today.Hour, today.Minute, today.Second),
            Ip = clientContext.Ip,
            Host = clientContext.Hostname,
            AttemptResult = LoginAttempt.Failed,
            Username = user?.Username ?? login,
        };

        if (user is null || !IsValidPassword(password, user.Password))
        {
            await loginLogService.RegisterLoginAttempt(auditLog);
            throw new UnauthorizedAccessException("Wrong email or password.");
        }
        else
        {
            auditLog.AttemptResult = LoginAttempt.Succeeded;
            await loginLogService.RegisterLoginAttempt(auditLog);
        }

        var signingKey = new SymmetricSecurityKey(
            Convert.FromBase64String(jwtOptions.Value.SecretKey!)); // TODO: argon

        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha512); // TODO: argon

        List<Claim> claims =
        [
            new Claim(CyberAppClaimTypes.UserId, $"{user.Id}"),
            new Claim(JwtRegisteredClaimNames.Sub, user.Username),
            new Claim(JwtRegisteredClaimNames.Name, user.Odb),
            new Claim(JwtRegisteredClaimNames.Email, user.Email)
        ];

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(jwtOptions.Value.ExpirationInMinutes),
            SigningCredentials = credentials,
            Issuer = jwtOptions.Value.Issuer,
            Audience = jwtOptions.Value.Audience
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var accessToken = tokenHandler.CreateToken(tokenDescriptor);


        var tokenString = tokenHandler.WriteToken(accessToken);

        return tokenString;
    }

    public async Task ChangePassword(ChangePasswordDto changePasswordDto)
    {
        uint uid = Convert.ToUInt32(changePasswordDto.UserId);

        var user = await userRepository.CustomGetByIdAsync(uid);

        if (user is null ||
            string.IsNullOrWhiteSpace(changePasswordDto.OldPassword) ||
            !IsValidPassword(changePasswordDto.OldPassword, user.Password))
        {
            throw new UnauthorizedAccessException("Błędne hasło.");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(changePasswordDto.NewPassword)) throw new ArgumentException("Pole nowego hasła nie może być puste.");
            byte[] newHashedPass = cryptographicService.SaltAndHashPass(changePasswordDto.NewPassword);

            string newHash = Convert.ToHexString(newHashedPass).ToLower() ?? "";

            if (user.Password == newHash) throw new ArgumentException("Nowe hasło nie może być takie same jak stare.");
            if (string.IsNullOrWhiteSpace(newHash)) throw new ArgumentException("Wystąpił błąd.");

            await userRepository.ChangePassword(changePasswordDto.UserId, newHash);
            await unitOfWork.SaveChangesAsync();
        }
    }

    public async Task SendResetPasswordRequest(string email, Uri validUrl)
    {
        var user = await userRepository.GetUserByEmail(email);
        if (user is null) return;

        var authority = new Uri(jwtOptions.Value.Audience!).Authority;

        var url = $"{validUrl.Scheme}://{authority}/resetPassword";

        var resetToken = passResetService.GenerateToken(user.Id.ToString());
        url = QueryHelpers.AddQueryString(url, "token", resetToken);

        var messageContent = EmailHelper.GetResetEmailContent(url);
        emailService.SendEmail(email, "Reset hasła", messageContent);
    }

    public async Task ResetPassword(string token, string newPassword)
    {
        var userId = passResetService.ValidateToken(token, out var isValid);
        if (!isValid) throw new UnauthorizedAccessException("Reset unieważniony po czasie. Wyślij nowe zapytanie o reset.");

        var user = await userRepository.CustomGetByIdAsync(UInt32.Parse(userId!));
        if (user is null) throw new ArgumentException("Wystąpił błąd podczas wyszukiwania użytkownika.");

        byte[] newHashedPass = cryptographicService.SaltAndHashPass(newPassword);
        string newHash = Convert.ToHexString(newHashedPass).ToLower() ?? "";

        if (user.Password == newHash) throw new ArgumentException("Nowe hasło nie może być takie samo jak obecne.");

        await userRepository.ChangePassword(user.Id, newHash);
        await unitOfWork.SaveChangesAsync();
    }
}
