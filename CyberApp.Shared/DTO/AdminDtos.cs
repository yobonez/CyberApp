namespace CyberApp.Shared.DTO;

public class AdminUserDto
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsBlocked { get; set; }
    public bool IsLockedOut { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTimeOffset? PasswordChangedAt { get; set; }
    public DateTimeOffset? PasswordExpiresAt { get; set; }
    public bool IsSystemAccount { get; set; }
}

public class SecuritySettingsDto
{
    public bool SequenceValidatorEnabled { get; set; }
    public int PasswordValidityDays { get; set; }
    public int InactivityTimeoutMinutes { get; set; }
    public int MaxFailedLoginAttempts { get; set; }
}

public class AlertDto
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Ip { get; set; }
    public bool IsAcknowledged { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
}

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}
