using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>Brute-force / password-spraying protection (exercise 2). The attempt limit per account is an admin setting in the DB.</summary>
public sealed class LoginProtectionOptions
{
    public const string LoginProtection = "LoginProtection";

    /// <summary>How long an account is locked once the failed-login limit is reached (exercise: 15 minutes).</summary>
    [Range(1, 1440)]
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>Per-IP limit independent of the login name (password spraying protection, bonus task).</summary>
    [Range(1, 10000)]
    public int IpMaxFailedAttempts { get; set; } = 20;

    [Range(1, 1440)]
    public int IpWindowMinutes { get; set; } = 10;

    [Range(1, 1440)]
    public int IpBlockMinutes { get; set; } = 15;
}
