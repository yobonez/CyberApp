using CyberApp.APIClient;

namespace CyberApp.Infrastructure;

public sealed class SecureTokenStore : ITokenStore
{
    private const string TokenKey = "cyberapp.auth-token";
    private const string RefreshKey = "cyberapp.refresh-token";

    public Task<string?> GetTokenAsync() => SecureStorage.Default.GetAsync(TokenKey);

    public Task<string?> GetRefreshTokenAsync() => SecureStorage.Default.GetAsync(RefreshKey);

    public async Task SetTokensAsync(string accessToken, string refreshToken)
    {
        await SecureStorage.Default.SetAsync(TokenKey, accessToken);
        await SecureStorage.Default.SetAsync(RefreshKey, refreshToken);
    }

    public Task ClearTokenAsync()
    {
        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(RefreshKey);
        return Task.CompletedTask;
    }
}
