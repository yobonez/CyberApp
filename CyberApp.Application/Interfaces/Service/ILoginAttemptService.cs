using CyberApp.ApplicationService.Models;
using CyberApp.Domain.Entities.Identity;

namespace CyberApp.ApplicationService.Interfaces.Service;

/// <summary>
/// Failed-login limits: per account (admin-configurable attempts, 15 minute lock) and per IP address
/// regardless of the login name (password-spraying protection). Unknown login names are tracked exactly like
/// real ones so lockout behaviour cannot be used to discover which accounts exist.
/// </summary>
public interface ILoginAttemptService
{
    Task<TimeSpan?> GetIpBlockRemainingAsync(string ip);

    /// <summary>Counts a failed attempt for the IP; returns true when this attempt made the IP blocked.</summary>
    Task<bool> RegisterIpFailureAsync(string ip);

    Task<TimeSpan?> GetLockRemainingAsync(string loginKey, ApplicationUser? user);

    /// <summary>Counts a failed attempt against the account (or the unknown login name) and locks it when the limit is reached.</summary>
    Task<LockoutResult> RegisterFailureAsync(string loginKey, ApplicationUser? user);

    Task RegisterSuccessAsync(string loginKey, ApplicationUser user);

    /// <summary>Admin unlock: clears the failure counter and lock.</summary>
    Task UnlockAsync(ApplicationUser user);
}
