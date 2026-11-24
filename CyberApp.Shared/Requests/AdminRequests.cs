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
    public bool SequenceValidatorEnabled { get; set; }

    [Range(0, 3650)]
    public int PasswordValidityDays { get; set; }

    [Range(1, 1440)]
    public int InactivityTimeoutMinutes { get; set; }

    [Range(1, 50)]
    public int MaxFailedLoginAttempts { get; set; }
}

public class CreateCategoryRequest
{
    [Required, MaxLength(100)]
    public required string Name { get; set; }
}