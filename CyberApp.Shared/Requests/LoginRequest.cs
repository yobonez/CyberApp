using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class LoginRequest
{
    [MaxLength(2048)]
    public string? TurnstileToken { get; set; }

    [Required, MaxLength(254)]
    public required string Email { get; set; }

    [Required, MaxLength(256)]
    public required string Password { get; set; }


    // zmyłkowe pole dla botów
    [MaxLength(256)]
    public string? Website { get; set; }
}