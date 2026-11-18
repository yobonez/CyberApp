using CyberApp.APIClient;

namespace CyberApp.Infrastructure;

public sealed class SecureTokenStore : ITokenStore
{
    private const string TokenKey = "cyberapp.auth-token";

    public Task<string?> GetTokenAsync() => SecureStorage.Default.GetAsync(TokenKey);

    public Task SetTokenAsync(string token) => SecureStorage.Default.SetAsync(TokenKey, token);

    public Task ClearTokenAsync()
    {
        SecureStorage.Default.Remove(TokenKey);
        return Task.CompletedTask;
    }
}
