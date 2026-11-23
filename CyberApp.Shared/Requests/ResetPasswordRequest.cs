using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class ResetPasswordRequest
{
    [Required, MaxLength(254)]
    public required string Email { get; set; }

    [Required, MaxLength(4096)]
    public required string ResetCode { get; set; }

    [Required, MaxLength(256)]
    public required string NewPassword { get; set; }

    [Required, MaxLength(256)]
    public required string ConfirmNewPassword { get; set; }

    [MaxLength(2048)]
    public string? TurnstileToken { get; set; }
}
