using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.APIClient.Clients;

public sealed class AuthControllerClient(HttpClient httpClient, ITokenStore tokenStore)
    : BaseClient(httpClient, tokenStore)
{
    private const string Controller = "api/Auth";

    public async Task<LoginResponseDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<LoginResponseDto>(Controller, request, cancellationToken)
        ?? throw new InvalidOperationException("The login endpoint returned an empty response.");

    public async Task<LoginResponseDto> LoginTwoFactorAsync(TwoFactorLoginRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<LoginResponseDto>($"{Controller}/login/2fa", request, cancellationToken)
        ?? throw new InvalidOperationException("The endpoint returned an empty response.");

    public async Task<LoginResponseDto> RegisterAsync(SignUpRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<LoginResponseDto>($"{Controller}/register", request, cancellationToken)
        ?? throw new InvalidOperationException("The register endpoint returned an empty response.");

    public async Task<string?> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<string>($"{Controller}/verifyEmail", request, cancellationToken);

    public Task<CurrentUserDto?> MeAsync(CancellationToken cancellationToken = default) =>
        GetAsync<CurrentUserDto>($"{Controller}/me", cancellationToken);

    /// <summary>Returns a fresh session: the old one is void after a password change.</summary>
    public async Task<LoginResponseDto> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<LoginResponseDto>($"{Controller}/changePassword", request, cancellationToken)
        ?? throw new InvalidOperationException("The endpoint returned an empty response.");

    public Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/forgotPassword", request, cancellationToken);

    public Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/sendResetPassword", request, cancellationToken);

    public Task LogoutAsync(CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/logout", cancellationToken);

    // ---- TOTP two-factor authentication
    public Task<TwoFactorStatusDto?> TwoFactorStatusAsync(CancellationToken cancellationToken = default) =>
        GetAsync<TwoFactorStatusDto>($"{Controller}/2fa/status", cancellationToken);

    public Task<TwoFactorSetupDto?> TwoFactorSetupAsync(CancellationToken cancellationToken = default) =>
        PostAsync<TwoFactorSetupDto>($"{Controller}/2fa/setup", cancellationToken);

    public Task<RecoveryCodesDto?> TwoFactorEnableAsync(TwoFactorEnableRequest request, CancellationToken cancellationToken = default) =>
        PostAsync<RecoveryCodesDto>($"{Controller}/2fa/enable", request, cancellationToken);

    public Task TwoFactorDisableAsync(TwoFactorDisableRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/2fa/disable", request, cancellationToken);
}
