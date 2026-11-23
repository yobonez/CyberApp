using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>Variant 3: administrator-issued one-time password, a 4-word phrase valid for 24 h.</summary>
public sealed class OneTimePasswordOptions
{
    public const string OneTimePassword = "OneTimePassword";

    [Range(1, 168)]
    public int ValidityHours { get; set; } = 24;
}
