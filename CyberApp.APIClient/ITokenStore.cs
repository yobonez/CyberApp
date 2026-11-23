namespace CyberApp.APIClient;

/// <summary>Application-owned secure storage for the access token and the refresh token.</summary>
public interface ITokenStore
{
    Task<string?> GetTokenAsync();
    Task<string?> GetRefreshTokenAsync();
    Task SetTokensAsync(string accessToken, string refreshToken);
    Task ClearTokenAsync();
}
