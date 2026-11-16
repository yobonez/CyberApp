using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Enums;
using System.Security.Cryptography;

namespace CyberApp.ApplicationService.Services;

public class UserService(
    IIdentityService identityService,
    ILoginLogService loginLogService,
    IClientAuditContext clientContext
    ) : IUserService
{
    private static string GenerateFourWordPassphrase()
    {
        string[] words = { "koń", "rower", "zima", "lampa", "drzewo", "chmura", "rzeka", "zegar", "okno", "książka" };
        var selected = Enumerable.Range(0, 4)
            .Select(_ => words[RandomNumberGenerator.GetInt32(words.Length)]);
        return string.Join("-", selected);
    }

    public async Task CreateAsync(CreateUserDto createUserDto, string password, string role = "Reader", bool byAdmin = false)
    {
        var userExistsByName = await identityService.UserExistByNameAsync(createUserDto.UserName);
        var userExistsByEmail = await identityService.UserExistByEmailAsync(createUserDto.Email);

        if (userExistsByName || userExistsByEmail)
            throw new WrongArgumentException("User already exists.");

        if (byAdmin) password = GenerateFourWordPassphrase();
        var result = await identityService.CreateUserAsync(createUserDto, password, byAdmin);

        if (result is not "Succeeded")
            throw new BadRequestException(result);

        await identityService.AddUserToRoleAsync(createUserDto.UserName, role);
    }

    public async Task VerifyEmailAsync(string email, string token)
    {
        var result = await identityService.VerifyEmailAsync(email, token);
        if (result is not "Succeeded")
            throw new BadRequestException($"An error occurred while verifying your email. {result}");
    }

    public async Task<string> LoginAsync(string email, string password, bool isRegistering = false)
    {
        var user = await identityService.GetUserByEmail(email) 
            ?? throw new UnauthorizedAccessException("Wrong email or password.");

        var today = DateTime.Now;

        var auditLog = new LoginLogDto()
        {
            Date = new DateOnly(today.Year, today.Month, today.Day),
            Time = new TimeOnly(today.Hour, today.Minute, today.Second),
            Ip = clientContext.Ip,
            Host = clientContext.Hostname,
            AttemptResult = LoginAttempt.Failed,
            Username = user.Username!
        };

        var jwtToken = await identityService.LoginAsync(email, password);
        if (jwtToken == "fail")
        {
            await loginLogService.RegisterLoginAttempt(auditLog);
            throw new UnauthorizedAccessException("Wrong email or password.");
        }
        else if (jwtToken == "tempExpired")
        {
            await loginLogService.RegisterLoginAttempt(auditLog);
            throw new UnauthorizedAccessException("Your one-time has been used or it expired. Reset password with \"Forgot password\" button.");
        }

        if (!isRegistering)
        {
            auditLog.AttemptResult = LoginAttempt.Succeeded;
            await loginLogService.RegisterLoginAttempt(auditLog);
        }


        if (jwtToken is null)
            throw new ArgumentException("Something went wrong.");

        if (string.IsNullOrEmpty(jwtToken))
            throw new UnauthorizedException("Wrong email or password.");

        return jwtToken;
    }

    public async Task SendForgotPasswordRequestAsync(ForgotPasswordDto forgotPasswordDto)
        => await identityService.SendForgotPasswordRequestAsync(forgotPasswordDto);

    public async Task ResetPasswordAsync(ResetPasswordDto resetPasswordDto)
    {
        var result = await identityService.ResetPasswordAsync(resetPasswordDto);
        if (result is not "Succeeded")
            throw new BadRequestException("An error occurred while resetting your password.");
    }

    private async Task AssignUserRoleAsync(string username, string role)
    {
        if (!await identityService.UserExistByNameAsync(username))
            throw new NotFoundException($"User {username} doesn't exist.");

        await identityService.AddUserToRoleAsync(username, role);
    }

    public async Task ChangePassword(ChangePasswordDto changePasswordDto)
    {
        var email = changePasswordDto.Email;

        var userExists = await identityService.UserExistByEmailAsync(email);
        if (userExists)
            await identityService.ChangeUserPassword(email, changePasswordDto.OldPassword, changePasswordDto.NewPassword);
    }
}