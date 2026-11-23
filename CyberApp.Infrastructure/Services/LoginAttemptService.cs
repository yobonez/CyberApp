using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Models;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace CyberApp.Infrastructure.Services;

/// <summary>
/// Failed-login accounting. Real accounts keep their counter / lock in the database (visible to admins, survives
/// restarts) and are updated with atomic SQL so parallel guesses cannot undercount. Unknown login names get the very
/// same behaviour from an in-memory record, so lockouts reveal nothing about which accounts exist.
/// </summary>
public sealed class LoginAttemptService(
    ApplicationDbContext db,
    IMemoryCache cache,
    ISecuritySettingsService settings,
    IOptions<LoginProtectionOptions> options) : ILoginAttemptService
{
    // ------------------------------------------------------------------ per IP

    public Task<TimeSpan?> GetIpBlockRemainingAsync(string ip)
    {
        TimeSpan? remaining = null;
        if (cache.TryGetValue(IpKey(ip), out IpRecord? record) && record is not null)
        {
            lock (record)
            {
                if (record.BlockedUntil is { } until && until > DateTime.UtcNow)
                    remaining = until - DateTime.UtcNow;
            }
        }

        return Task.FromResult(remaining);
    }

    public Task<bool> RegisterIpFailureAsync(string ip)
    {
        var config = options.Value;
        var window = TimeSpan.FromMinutes(config.IpWindowMinutes);
        var block = TimeSpan.FromMinutes(config.IpBlockMinutes);
        var now = DateTime.UtcNow;

        var record = cache.GetOrCreate(IpKey(ip), entry =>
        {
            entry.SlidingExpiration = window + block;
            return new IpRecord();
        })!;

        var newlyBlocked = false;
        lock (record)
        {
            if (record.BlockedUntil is { } until && until > now)
                return Task.FromResult(false); // already blocked

            record.Times.RemoveAll(t => now - t > window);
            record.Times.Add(now);

            if (record.Times.Count >= config.IpMaxFailedAttempts)
            {
                record.BlockedUntil = now + block;
                record.Times.Clear();
                newlyBlocked = true;
            }
        }

        return Task.FromResult(newlyBlocked);
    }

    // ------------------------------------------------------------------ per account

    public Task<TimeSpan?> GetLockRemainingAsync(string loginKey, ApplicationUser? user)
    {
        var now = DateTimeOffset.UtcNow;
        TimeSpan? remaining = null;

        if (user is not null)
        {
            if (user.LockoutEnd is { } end && end > now)
                remaining = end - now;
        }
        else if (cache.TryGetValue(UnknownKey(loginKey), out UnknownAccount? unknown) && unknown is not null)
        {
            lock (unknown)
            {
                if (unknown.LockedUntil is { } until && until > now.UtcDateTime)
                    remaining = until - now.UtcDateTime;
            }
        }

        return Task.FromResult(remaining);
    }

    public async Task<LockoutResult> RegisterFailureAsync(string loginKey, ApplicationUser? user)
    {
        var max = (await settings.GetAsync()).MaxFailedLoginAttempts;
        var lockFor = TimeSpan.FromMinutes(options.Value.LockoutMinutes);

        if (user is null)
            return RegisterUnknownFailure(loginKey, max, lockFor);

        // Atomic increment in the database; no read-modify-write race between parallel requests.
        await db.Users.Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.AccessFailedCount, u => u.AccessFailedCount + 1));
        var count = await db.Users.Where(u => u.Id == user.Id).Select(u => u.AccessFailedCount).FirstAsync();

        if (count >= max)
        {
            var lockUntil = DateTimeOffset.UtcNow + lockFor;
            await db.Users.Where(u => u.Id == user.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.LockoutEnd, lockUntil)
                    .SetProperty(u => u.AccessFailedCount, 0));
            await db.Entry(user).ReloadAsync();
            return new LockoutResult(true, true, lockFor, max, max);
        }

        await db.Entry(user).ReloadAsync();
        return new LockoutResult(false, false, TimeSpan.Zero, count, max);
    }

    public async Task RegisterSuccessAsync(string loginKey, ApplicationUser user)
    {
        if (user.AccessFailedCount == 0 && user.LockoutEnd is null)
            return;

        await db.Users.Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.AccessFailedCount, 0)
                .SetProperty(u => u.LockoutEnd, (DateTimeOffset?)null));
        await db.Entry(user).ReloadAsync();
    }

    public async Task UnlockAsync(ApplicationUser user) => await RegisterSuccessAsync(user.Email ?? "", user);

    private LockoutResult RegisterUnknownFailure(string loginKey, int max, TimeSpan lockFor)
    {
        var record = cache.GetOrCreate(UnknownKey(loginKey), entry =>
        {
            entry.SlidingExpiration = lockFor + TimeSpan.FromHours(1);
            return new UnknownAccount();
        })!;

        lock (record)
        {
            record.Failed++;
            if (record.Failed >= max)
            {
                record.Failed = 0;
                record.LockedUntil = DateTime.UtcNow + lockFor;
                return new LockoutResult(true, true, lockFor, max, max);
            }

            return new LockoutResult(false, false, TimeSpan.Zero, record.Failed, max);
        }
    }

    private static string IpKey(string ip) => $"login:ip:{ip}";
    private static string UnknownKey(string loginKey) => $"login:unknown:{loginKey}";

    private sealed class IpRecord
    {
        public List<DateTime> Times { get; } = [];
        public DateTime? BlockedUntil { get; set; }
    }

    private sealed class UnknownAccount
    {
        public int Failed { get; set; }
        public DateTime? LockedUntil { get; set; }
    }
}
