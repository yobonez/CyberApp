using CyberApp.ApplicationService.DTO;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IUserService
{
    public Task CreateAsync(CreateUserDto createUserDto, string password, string role = "Reader", bool byAdmin = false);
    public Task VerifyEmailAsync(string email, string token);
    public Task<string> LoginAsync(string email, string password, bool isRegistering = false);
    public Task SendForgotPasswordRequestAsync(ForgotPasswordDto forgotPasswordDto);
    public Task ResetPasswordAsync(ResetPasswordDto resetPasswordDto);
    Task ChangePassword(ChangePasswordDto changePasswordDto);
}
