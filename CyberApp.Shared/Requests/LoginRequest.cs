using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class LoginRequest
{
    /// <summary>CAPTCHA token. Nullable on purpose: a missing token must be rejected (and audited) by the CAPTCHA check, not by model binding.</summary>
    [MaxLength(2048)]
    public string? TurnstileToken { get; set; }

    [Required, MaxLength(254)]
    public required string Email { get; set; }

    [Required, MaxLength(256)]
    public required string Password { get; set; }

    /// <summary>
    /// Honeypot field. It is never rendered to a human (the MAUI app keeps it invisible),
    /// so any non-empty value means an automated client filled in every field it found.
    /// </summary>
    [MaxLength(256)]
    public string? Website { get; set; }
}
