using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>
/// Dane konta, które jest intencjonalnie "zleakowane" w mailu, żeby w razie jego użycia móc zgłosić incydent.
/// </summary>
public sealed class HoneytokenOptions
{
    public const string Honeytokens = "Honeytokens";

    [Required, EmailAddress]
    public string AccountEmail { get; set; } = "backup.admin@cyberapp.local";

    [Required, MinLength(3)]
    public string AccountUserName { get; set; } = "backup.admin";

    [Required, MinLength(8)]
    public string AccountPassword { get; set; } = "Winter2025!Backup#Admin";

    [Required, EmailAddress]
    public string LeakMailbox { get; set; } = "it-notes@cyberapp.local";

    [Required, MinLength(3)]
    public string ArticleSlug { get; set; } = "internal-backup-recovery-runbook";

    /// <summary>
    /// URL do umieszczenia w artykule, po którego kliknięciu triggeruje się alert CanaryTokens.
    /// </summary>
    public string? CanaryArticleUrl { get; set; }

    /// <summary>
    /// Współdzielony sekret w URL weebhoka <c>POST /api/Canary/{WebhookSecret}</c> (ustawić jako URL webhooka tokena z canarytokens.org). 
    /// Zostawić puste jak niepotrzebny ten endpoint.
    /// </summary>
    public string? WebhookSecret { get; set; }
}