using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class AdminCreateUserRequest
{
    [Required, MaxLength(64)]
    public required string UserName { get; set; }

    [Required, MaxLength(254)]
    public required string Email { get; set; }

    [Required, MaxLength(32)]
    public required string Role { get; set; }
}

public class AdminUpdateUserRequest
{
    [Required, MaxLength(64)]
    public required string UserName { get; set; }

    [Required, MaxLength(254)]
    public required string Email { get; set; }

    [Required, MaxLength(32)]
    public required string Role { get; set; }
}

public class UpdateSecuritySettingsRequest
{
    /// <summary>Policy "no keyboard sequences / ascending runs" (variant 3 extra password rule).</summary>
    public bool SequenceValidatorEnabled { get; set; }

    /// <summary>Password validity in days; 0 disables expiry (NIST does not recommend periodic changes).</summary>
    [Range(0, 3650)]
    public int PasswordValidityDays { get; set; }

    /// <summary>Minutes of inactivity after which the session is voided.</summary>
    [Range(1, 1440)]
    public int InactivityTimeoutMinutes { get; set; }

    /// <summary>Failed logins after which the account is locked (for the fixed 15 minutes).</summary>
    [Range(1, 50)]
    public int MaxFailedLoginAttempts { get; set; }
}

public class CreateCategoryRequest
{
    [Required, MaxLength(100)]
    public required string Name { get; set; }
}
