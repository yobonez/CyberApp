using CyberApp.ApplicationService.Interfaces.Service;
using Microsoft.Extensions.Caching.Memory;

namespace CyberApp.ApplicationService.Services;

internal class TokenRevocationService(IMemoryCache cache) : ITokenRevocationService
{
    public void RevokeSession(string sid, DateTime expiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(sid) || expiresAtUtc <= DateTime.UtcNow)
            return;

        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpiration = new DateTimeOffset(expiresAtUtc)
        };

        cache.Set(sid, true, options);
    }

    public bool IsSessionRevoked(string sid)
    {
        return !string.IsNullOrWhiteSpace(sid) && cache.TryGetValue(sid, out _);
    }
}