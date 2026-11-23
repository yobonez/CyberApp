using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>
/// Canarytokens / honeytokens (exercise 2, task 5). The trap account's credentials are intentionally
/// "leaked" (mailed to <see cref="LeakMailbox"/> through the e-mail service), so they are not secrets.
/// </summary>
public sealed class HoneytokenOptions
{
    public const string Honeytokens = "Honeytokens";

    [Required, EmailAddress]
    public string AccountEmail { get; set; } = "backup.admin@cyberapp.local";

    [Required, MinLength(3)]
    public string AccountUserName { get; set; } = "backup.admin";

    /// <summary>Bait password. It does not have to satisfy the password policy; the account never gets a session.</summary>
    [Required, MinLength(8)]
    public string AccountPassword { get; set; } = "Winter2025!Backup#Admin";

    /// <summary>Mailbox that receives the "leaked" credentials message (an attacker-readable place).</summary>
    [Required, EmailAddress]
    public string LeakMailbox { get; set; } = "it-notes@cyberapp.local";

    /// <summary>Slug of the trap article. Nobody has a reason to open it.</summary>
    [Required, MinLength(3)]
    public string ArticleSlug { get; set; } = "internal-backup-recovery-runbook";

    /// <summary>
    /// Optional canarytokens.org token (e.g. "Web bug / URL") embedded in the trap article body.
    /// Opening it makes canarytokens.org e-mail you (and call the webhook below, if configured).
    /// </summary>
    public string? CanaryArticleUrl { get; set; }

    /// <summary>
    /// Shared secret in the webhook URL: <c>POST /api/Canary/{WebhookSecret}</c> (set it as the token's webhook URL
    /// at canarytokens.org). Leave empty to disable the endpoint.
    /// </summary>
    public string? WebhookSecret { get; set; }
}
