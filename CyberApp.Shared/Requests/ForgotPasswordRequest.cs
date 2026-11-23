using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class ForgotPasswordRequest
{
    [Required, MaxLength(254)]
    public required string Email { get; set; }

    [MaxLength(2048)]
    public string? TurnstileToken { get; set; }
}
