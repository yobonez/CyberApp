using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public sealed class SessionOptions
{
    public const string Session = "Session";

    [Range(1, 720)]
    public int AbsoluteLifetimeHours { get; set; } = 12;

    [Range(1, 600)]
    public int ActivityWriteThrottleSeconds { get; set; } = 30;
}