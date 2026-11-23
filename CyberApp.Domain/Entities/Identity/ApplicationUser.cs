using Microsoft.AspNetCore.Identity;

namespace CyberApp.Domain.Entities.Identity
{
    public class ApplicationUser : IdentityUser
    {
        /// <summary>The user must set their own password before anything else is allowed (first login / expired password).</summary>
        public bool MustChangePassword { get; set; }

        /// <summary>Validity of the one-time password issued by an administrator.</summary>
        public DateTimeOffset? TemporaryPasswordExpiresAt { get; set; }

        /// <summary>The one-time password was already used to log in once; it cannot be used again.</summary>
        public DateTimeOffset? TemporaryPasswordUsedAt { get; set; }

        /// <summary>When the current password was set. Drives the "password valid for N days" policy.</summary>
        public DateTimeOffset? PasswordChangedAt { get; set; }

        /// <summary>Manually blocked by an administrator (independent of the brute-force lockout).</summary>
        public bool IsBlocked { get; set; }
        public DateTimeOffset? BlockedAt { get; set; }

        /// <summary>Honeytoken account: any use is an incident and never yields a session.</summary>
        public bool IsHoneypot { get; set; }

        /// <summary>The fixed ADMIN account: cannot be deleted, blocked or demoted.</summary>
        public bool IsSystemAccount { get; set; }

        public ICollection<Article> Articles { get; set; } = new List<Article>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}
