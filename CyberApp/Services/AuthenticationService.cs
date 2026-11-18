using CyberApp.APIClient;
using CyberApp.APIClient.Clients;
using CyberApp.Shared.Requests;
using System.Text.Json;

namespace CyberApp.Services;

public sealed class AuthenticationService(
    AuthControllerClient authClient,
    ITokenStore tokenStore) : IAuthenticationService
{
    private string? _cachedToken;

    public bool IsAuthenticated => GetTokenPayload() is { ExpiresAt: var expiresAt } && expiresAt > DateTimeOffset.UtcNow;
    public string? Username => GetTokenPayload()?.Username;

    public bool HasRole(string role) =>
        GetTokenPayload()?.Roles.Any(value => string.Equals(value, role, StringComparison.OrdinalIgnoreCase)) == true;

    public async Task RestoreSessionAsync()
    {
        _cachedToken = await tokenStore.GetTokenAsync();
        if (GetTokenPayload() is not { ExpiresAt: var expiresAt } || expiresAt <= DateTimeOffset.UtcNow)
        {
            _cachedToken = null;
            await tokenStore.ClearTokenAsync();
        }
    }

    public async Task SignInAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var token = await authClient.LoginAsync(request, cancellationToken);
        await SaveTokenAsync(token);
    }

    public async Task RegisterAsync(SignUpRequest request, CancellationToken cancellationToken = default)
    {
        var token = await authClient.RegisterAsync(request, cancellationToken);
        await SaveTokenAsync(token);
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default) =>
        _ = await authClient.VerifyEmailAsync(request, cancellationToken);

    public Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default) =>
        authClient.ChangePasswordAsync(request, cancellationToken);

    public Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default) =>
        authClient.ForgotPasswordAsync(request, cancellationToken);

    public Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        authClient.ResetPasswordAsync(request, cancellationToken);

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await authClient.LogoutAsync(cancellationToken);
        }
        finally
        {
            _cachedToken = null;
            await tokenStore.ClearTokenAsync();
        }
    }

    private async Task SaveTokenAsync(string token)
    {
        _cachedToken = token;
        await tokenStore.SetTokenAsync(token);
    }

    private TokenPayload? GetTokenPayload()
    {
        if (_cachedToken is null)
        {
            // The UI is constructed after the first login in the current app process.
            // The secure-store token is loaded asynchronously by RestoreSessionAsync.
            return null;
        }

        var parts = _cachedToken.Split('.');
        if (parts.Length < 2)
            return null;

        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + ((4 - payload.Length % 4) % 4), '=');
            using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
            var root = document.RootElement;

            string? username = GetString(root, "username") ?? GetString(root, "unique_name");
            var roles = new List<string>();
            AddRole(root, "role", roles);
            AddRole(root, "roles", roles);
            AddRole(root, "http://schemas.microsoft.com/ws/2008/06/identity/claims/role", roles);
            var expiresAt = root.TryGetProperty("exp", out var exp) && exp.TryGetInt64(out var expiresUnix)
                ? DateTimeOffset.FromUnixTimeSeconds(expiresUnix)
                : DateTimeOffset.MinValue;
            return new TokenPayload(_cachedToken, username, roles, expiresAt);
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static void AddRole(JsonElement root, string name, ICollection<string> roles)
    {
        if (!root.TryGetProperty(name, out var value))
            return;

        if (value.ValueKind == JsonValueKind.String)
        {
            var role = value.GetString();
            if (!string.IsNullOrWhiteSpace(role) && !roles.Contains(role, StringComparer.OrdinalIgnoreCase))
                roles.Add(role);
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } role &&
                    !roles.Contains(role, StringComparer.OrdinalIgnoreCase))
                    roles.Add(role);
            }
        }
    }

    private sealed record TokenPayload(string Token, string? Username, List<string> Roles, DateTimeOffset ExpiresAt);
}
