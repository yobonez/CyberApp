using CyberApp.ApplicationService.DTO;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IUserService
{
    /// <summary>Creates an account. <paramref name="byAdmin"/>: a one-time password is generated and e-mailed instead of using <paramref name="password"/>.</summary>
    Task CreateAsync(CreateUserDto createUserDto, string password, string role = "Reader", bool byAdmin = false);

    Task<LoginResponseDto> RegisterAsync(SignUpRequest request, string callbackUrl);
    Task VerifyEmailAsync(string email, string token);

    Task<LoginResponseDto> LoginAsync(LoginRequest request);
    Task<LoginResponseDto> LoginTwoFactorAsync(TwoFactorLoginRequest request);
    Task<LoginResponseDto> RefreshAsync(RefreshRequest request);
    Task LogoutAsync();

    Task<LoginResponseDto> ChangePasswordAsync(string userId, ChangePasswordRequest request);
    Task SendForgotPasswordRequestAsync(ForgotPasswordDto forgotPasswordDto);
    Task ResetPasswordAsync(ResetPasswordRequest request);

    Task<CurrentUserDto> GetCurrentUserAsync(string userId);

    Task<TwoFactorStatusDto> GetTwoFactorStatusAsync(string userId);
    Task<TwoFactorSetupDto> BeginTwoFactorSetupAsync(string userId);
    Task<RecoveryCodesDto> EnableTwoFactorAsync(string userId, TwoFactorEnableRequest request);
    Task DisableTwoFactorAsync(string userId, TwoFactorDisableRequest request);
}
