using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.Services;

public interface IAuthenticationService
{
    bool IsAuthenticated { get; }
    string? Username { get; }

    /// <summary>The user signed in with a one-time password (or the password expired) and must set a new one first.</summary>
    bool MustChangePassword { get; }

    /// <summary>Why the session ended on its own (inactivity, ...). Shown once on the login page.</summary>
    string? EndReason { get; set; }

    /// <summary>The session ended without the user asking (inactivity timer, server voided it).</summary>
    event Action? SessionEnded;

    bool HasRole(string role);
    void NotifyActivity();
    Task RestoreSessionAsync();

    /// <summary>Password step. If the result says RequiresTwoFactor, finish with <see cref="CompleteTwoFactorAsync"/>.</summary>
    Task<LoginResponseDto> SignInAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<LoginResponseDto> CompleteTwoFactorAsync(string twoFactorToken, string code, CancellationToken cancellationToken = default);
    Task RegisterAsync(SignUpRequest request, CancellationToken cancellationToken = default);
    Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
}
