using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class SignUpRequest
{
    [Required, MaxLength(254)]
    public required string Email { get; set; }

    [Required, MaxLength(64)]
    public required string Username { get; set; }

    [Required, MaxLength(256)]
    public required string Password { get; set; }

    [MaxLength(2048)]
    public string? TurnstileToken { get; set; }
}
