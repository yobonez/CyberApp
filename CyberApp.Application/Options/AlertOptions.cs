using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>Detection rules (exercise 3, task 5). Variant 3 rule: login between 22:00 and 06:00.</summary>
public sealed class AlertOptions
{
    public const string Alerts = "Alerts";

    /// <summary>Rule 1: at least this many failed logins on one account...</summary>
    [Range(1, 1000)]
    public int FailedLoginThreshold { get; set; } = 5;

    /// <summary>...within this many minutes.</summary>
    [Range(1, 1440)]
    public int FailedLoginWindowMinutes { get; set; } = 5;

    /// <summary>Rule 2 (variant 3): a successful login at night. Local time in <see cref="TimeZoneId"/>.</summary>
    [Required, RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$")]
    public string NightStart { get; set; } = "22:00";

    [Required, RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$")]
    public string NightEnd { get; set; } = "06:00";

    /// <summary>IANA or Windows time-zone id used to interpret the night window (falls back to the server's local zone).</summary>
    public string TimeZoneId { get; set; } = "Europe/Warsaw";
}
