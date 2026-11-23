namespace CyberApp.Domain.Entities;

public enum AlertType
{
    BruteForce = 0,
    NightLogin = 1,
    BotDetected = 2,
    HoneypotAccount = 3,
    HoneypotArticle = 4,
    CanaryToken = 5,
    RefreshTokenReuse = 6,
    IpBlocked = 7
}

public enum AlertSeverity
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

/// <summary>An alert shown in the admin panel (variant 3 alert channel) and forwarded to Discord.</summary>
public class SecurityAlert
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public AlertType Type { get; set; }
    public AlertSeverity Severity { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Ip { get; set; }

    public bool IsAcknowledged { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
}
