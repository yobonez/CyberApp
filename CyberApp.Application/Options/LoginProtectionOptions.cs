using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public sealed class LoginProtectionOptions
{
    public const string LoginProtection = "LoginProtection";

    [Range(1, 1440)]
    public int LockoutMinutes { get; set; } = 15;

    [Range(1, 10000)]
    public int IpMaxFailedAttempts { get; set; } = 20;

    [Range(1, 1440)]
    public int IpWindowMinutes { get; set; } = 10;

    [Range(1, 1440)]
    public int IpBlockMinutes { get; set; } = 15;
}