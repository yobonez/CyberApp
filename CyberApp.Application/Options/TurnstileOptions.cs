using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

// TODO
public class TurnstileOptions
{
    public const string Turnstile = "Turnstile";

    [Required]
    public required string SiteKey { get; set; }
    [Required]
    public required string SecretKey { get; set; }
}
