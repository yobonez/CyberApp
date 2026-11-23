using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>Static session limits. The inactivity timeout itself is an admin setting in the DB.</summary>
public sealed class SessionOptions
{
    public const string Session = "Session";

    /// <summary>Hard cap of a session, regardless of activity.</summary>
    [Range(1, 720)]
    public int AbsoluteLifetimeHours { get; set; } = 12;

    /// <summary>The "last activity" timestamp is written to the database at most this often per session.</summary>
    [Range(1, 600)]
    public int ActivityWriteThrottleSeconds { get; set; } = 30;
}
