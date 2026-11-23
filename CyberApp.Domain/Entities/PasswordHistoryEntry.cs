using CyberApp.Domain.Entities.Identity;

namespace CyberApp.Domain.Entities;

/// <summary>A password hash the user has used in the past (so it cannot be reused).</summary>
public class PasswordHistoryEntry
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
