using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IUserService
{
    Task<string> LoginAsync(string login, string password);
    Task ChangePassword(ChangePasswordDto changePasswordDto);
    Task SendResetPasswordRequest(string email, Uri url);
    Task ResetPassword(string token, string newPassword);
}
