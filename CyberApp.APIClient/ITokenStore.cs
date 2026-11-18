namespace CyberApp.APIClient;

/// <summary>Application-owned secure storage abstraction for the API bearer token.</summary>
public interface ITokenStore
{
    Task<string?> GetTokenAsync();
    Task SetTokenAsync(string token);
    Task ClearTokenAsync();
}
