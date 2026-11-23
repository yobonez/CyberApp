namespace CyberApp.Domain.Entities;

/// <summary>
/// Single-row table with the policies an administrator can change at runtime through the API
/// (as opposed to static configuration that only the systems administrator can edit).
/// </summary>
public class SecuritySettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    /// <summary>Variant 3 password rule: no keyboard sequences / ascending runs.</summary>
    public bool SequenceValidatorEnabled { get; set; } = true;

    /// <summary>Password validity in days. 0 = passwords never expire.</summary>
    public int PasswordValidityDays { get; set; } = 90;

    /// <summary>Session is voided after this many minutes without activity.</summary>
    public int InactivityTimeoutMinutes { get; set; } = 15;

    /// <summary>Failed logins after which the account is locked (duration: LoginProtection:LockoutMinutes).</summary>
    public int MaxFailedLoginAttempts { get; set; } = 5;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
}
