using Microsoft.AspNetCore.Identity;

namespace CyberApp.Domain.Entities.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public bool MustChangePassword { get; set; }

        public DateTimeOffset? TemporaryPasswordExpiresAt { get; set; }

        public DateTimeOffset? TemporaryPasswordUsedAt { get; set; }

        public DateTimeOffset? PasswordChangedAt { get; set; }

        public bool IsBlocked { get; set; }
        public DateTimeOffset? BlockedAt { get; set; }

        public bool IsHoneypot { get; set; }

        public bool IsSystemAccount { get; set; }

        public ICollection<Article> Articles { get; set; } = new List<Article>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}