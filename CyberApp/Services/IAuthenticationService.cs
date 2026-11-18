using CyberApp.Shared.Requests;

namespace CyberApp.Services;

public interface IAuthenticationService
{
    bool IsAuthenticated { get; }
    string? Username { get; }
    bool HasRole(string role);
    Task RestoreSessionAsync();
    Task SignInAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task RegisterAsync(SignUpRequest request, CancellationToken cancellationToken = default);
    Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
}
