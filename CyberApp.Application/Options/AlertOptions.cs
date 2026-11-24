using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

// opcje alertów pod wariant 3 5 loginów na 5 minut i dostęp od 22 do 6
public sealed class AlertOptions
{
    public const string Alerts = "Alerts";

    [Range(1, 1000)]
    public int FailedLoginThreshold { get; set; } = 5;

    [Range(1, 1440)]
    public int FailedLoginWindowMinutes { get; set; } = 5;

    [Required, RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$")]
    public string NightStart { get; set; } = "22:00";

    [Required, RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$")]
    public string NightEnd { get; set; } = "06:00";

    public string TimeZoneId { get; set; } = "Europe/Warsaw";
}