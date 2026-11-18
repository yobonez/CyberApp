using CyberApp.Shared.Requests;

namespace CyberApp.APIClient.Clients;

public sealed class AuthControllerClient(HttpClient httpClient, ITokenStore tokenStore)
    : BaseClient(httpClient, tokenStore)
{
    private const string Controller = "api/Auth";

    public async Task<string> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<string>($"{Controller}", request, cancellationToken)
        ?? throw new InvalidOperationException("The login endpoint returned an empty token.");

    public async Task<string> RegisterAsync(SignUpRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<string>($"{Controller}/register", request, cancellationToken)
        ?? throw new InvalidOperationException("The register endpoint returned an empty token.");

    public async Task<string?> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<string>($"{Controller}/verifyEmail", request, cancellationToken);

    public Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/changePassword", request, cancellationToken);

    public Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/forgotPassword", request, cancellationToken);

    public Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/sendResetPassword", request, cancellationToken);

    public Task LogoutAsync(CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/logout", cancellationToken);
}
