using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public sealed class TurnstileOptions
{
    public const string Turnstile = "Turnstile";

    [Required, MinLength(1)]
    public required string SiteKey { get; set; }

    [Required, MinLength(1)]
    public required string SecretKey { get; set; }
}
