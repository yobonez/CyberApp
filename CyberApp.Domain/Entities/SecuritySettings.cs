namespace CyberApp.Domain.Entities;

public class SecuritySettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    public bool SequenceValidatorEnabled { get; set; } = true;

    public int PasswordValidityDays { get; set; } = 90;

    public int InactivityTimeoutMinutes { get; set; } = 15;

    public int MaxFailedLoginAttempts { get; set; } = 5;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
}