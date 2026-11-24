using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class ChangePasswordRequest
{
    [Required, MaxLength(256)]
    public required string OldPassword { get; set; }

    [Required, MaxLength(256)]
    public required string NewPassword { get; set; }

    [Required, MaxLength(256)]
    public required string ConfirmNewPassword { get; set; }

    [MaxLength(2048)]
    public string? TurnstileToken { get; set; }
}