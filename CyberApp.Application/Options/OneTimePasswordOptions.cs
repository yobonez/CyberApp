using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public sealed class OneTimePasswordOptions
{
    public const string OneTimePassword = "OneTimePassword";

    [Range(1, 168)]
    public int ValidityHours { get; set; } = 24;
}