using CyberApp.Domain.Entities.Identity;

namespace CyberApp.Domain.Entities;

public class UserSession
{
    public string Id { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    public DateTime AbsoluteExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }

    public string RefreshTokenHash { get; set; } = string.Empty;

    public string? PreviousRefreshTokenHash { get; set; }

    public bool MustChangePassword { get; set; }
    public string? Ip { get; set; }
}