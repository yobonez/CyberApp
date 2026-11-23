using CyberApp.Domain.Entities.Identity;

namespace CyberApp.Domain.Entities;

/// <summary>
/// Server-side session behind an access-token/refresh-token pair. The session id is the
/// <c>sid</c> claim of the JWT. Keeping it in the database lets the API void a session after
/// inactivity, on logout, after a password change or when refresh-token reuse is detected.
/// </summary>
public class UserSession
{
    public string Id { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    /// <summary>Hard upper bound of the session lifetime, independent of activity.</summary>
    public DateTime AbsoluteExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }

    /// <summary>SHA-256 (hex) of the current refresh-token secret. The secret itself is never stored.</summary>
    public string RefreshTokenHash { get; set; } = string.Empty;

    /// <summary>Hash of the previously issued refresh token; presenting it again means the token leaked.</summary>
    public string? PreviousRefreshTokenHash { get; set; }

    public bool MustChangePassword { get; set; }
    public string? Ip { get; set; }
}
