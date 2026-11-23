using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities;
using CyberApp.Shared.Claims;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberApp.ApplicationService.Services;

/// <summary>
/// Honeytokens (exercise 2, task 5): resources nobody legitimate touches, so every use is an incident.
/// (1) a trap ACCOUNT whose credentials are "leaked" by e-mail, (2) a trap ARTICLE that carries a canarytokens.org
/// URL, (3) a webhook that lets canarytokens.org report hits to this application.
/// </summary>
public sealed class HoneytokenService(
    IIdentityService identity,
    IArticleRepository articles,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    IEmailService email,
    IAlertService alerts,
    IAuditLogService audit,
    IClientAuditContext client,
    IOptions<HoneytokenOptions> options,
    ILogger<HoneytokenService> logger) : IHoneytokenService
{
    public async Task OnAccountUsedAsync(string userName, string? ip)
    {
        await audit.LogAsync(AuditActions.HoneytokenAccount, AuditResult.Denied,
            $"INCIDENT: login attempt on the honeytoken account '{userName}'.", userName);
        await alerts.RaiseAsync(AlertType.HoneypotAccount, AlertSeverity.Critical,
            $"Honeytoken account '{userName}' was used to log in. The credentials were planted, so someone found them.",
            userName, ip);
    }

    public async Task OnArticleAccessedAsync(Article article)
    {
        var who = client.UserName ?? "anonymous";
        await audit.LogAsync(AuditActions.HoneytokenArticle, AuditResult.Denied,
            $"INCIDENT: honeytoken article '{article.Slug}' was opened by '{who}'.", who);
        await alerts.RaiseAsync(AlertType.HoneypotArticle, AlertSeverity.Critical,
            $"Honeytoken article '{article.Slug}' was opened by '{who}'. Nobody has a reason to read it.",
            who, client.Ip);
    }

    public async Task<bool> HandleCanaryWebhookAsync(string secret, string payload)
    {
        var expected = options.Value.WebhookSecret;
        if (string.IsNullOrWhiteSpace(expected))
            return false;

        // Hash first so the comparison time does not depend on the length of the secret.
        var a = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        var b = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        if (!CryptographicOperations.FixedTimeEquals(a, b))
            return false;

        var summary = Summarize(payload);
        await audit.LogAsync(AuditActions.CanaryWebhook, AuditResult.Denied,
            $"INCIDENT: canarytokens.org reported a triggered token. {summary}", "canarytokens.org");
        await alerts.RaiseAsync(AlertType.CanaryToken, AlertSeverity.Critical,
            $"A Canarytoken was triggered. {summary}", "canarytokens.org", client.Ip);
        return true;
    }

    public async Task PlantAsync()
    {
        var config = options.Value;

        // --- trap account -------------------------------------------------------------------
        if (!await identity.UserExistByEmailAsync(config.AccountEmail) &&
            !await identity.UserExistByNameAsync(config.AccountUserName))
        {
            var outcome = await identity.CreateHoneypotUserAsync(config.AccountUserName, config.AccountEmail, config.AccountPassword);
            if (outcome.Succeeded)
            {
                // The "leak": credentials land in an attacker-readable mailbox (here: the e-mail service's log).
                email.SendEmail(config.LeakMailbox, "[INTERNAL] backup admin account - do not forward",
                    $"""
                     <p>Backup administrator account for the CyberApp console (emergency use only):</p>
                     <p>login: <b>{System.Net.WebUtility.HtmlEncode(config.AccountEmail)}</b><br/>
                     password: <b>{System.Net.WebUtility.HtmlEncode(config.AccountPassword)}</b></p>
                     <p>Recovery notes are in the internal runbook: /articles/{System.Net.WebUtility.HtmlEncode(config.ArticleSlug)}</p>
                     """);
                logger.LogInformation("Honeytoken account '{User}' planted.", config.AccountUserName);
            }
            else
            {
                logger.LogWarning("Could not create the honeytoken account: {Errors}", outcome.Describe());
            }
        }

        // --- trap article -------------------------------------------------------------------
        if (await articles.SlugExistsAsync(config.ArticleSlug))
            return;

        var admins = await identity.GetAllRoleUsersAsync(RoleNames.Administrator);
        var authorId = admins.FirstOrDefault()?.Id;
        if (authorId is null)
        {
            logger.LogWarning("Honeytoken article not planted: no administrator exists yet.");
            return;
        }

        var category = (await categories.GetAllOrderedAsync()).FirstOrDefault();
        if (category is null)
        {
            category = new Category { Name = "Internal", Slug = "internal" };
            await categories.AddAsync(category);
            await unitOfWork.SaveChangesAsync();
        }

        var body = "Production backup & recovery runbook (INTERNAL - DO NOT PUBLISH).\n\n" +
                   "Backup admin: see the e-mail 'backup admin account'. Offsite copy: nightly 02:00.\n";
        if (!string.IsNullOrWhiteSpace(config.CanaryArticleUrl))
            body += $"\nFull credential sheet: {config.CanaryArticleUrl}\n";

        await articles.AddAsync(new Article
        {
            Title = "Internal backup & recovery runbook",
            Slug = config.ArticleSlug,
            Summary = "Internal runbook for disaster recovery.",
            Content = body,
            Status = ArticleStatus.Published,
            PublishedAt = DateTime.UtcNow,
            CategoryId = category.Id,
            AuthorId = authorId,
            IsHoneytoken = true
        });
        await unitOfWork.SaveChangesAsync();
        logger.LogInformation("Honeytoken article '{Slug}' planted.", config.ArticleSlug);
    }

    /// <summary>Extracts the interesting bits of a canarytokens.org webhook body without trusting its shape.</summary>
    private static string Summarize(string payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;
            var memo = Read(root, "memo");
            var time = Read(root, "time");
            string? srcIp = null;
            if (root.TryGetProperty("additional_data", out var extra) && extra.ValueKind == JsonValueKind.Object)
                srcIp = Read(extra, "src_ip");

            return $"memo='{memo}' time='{time}' src_ip='{srcIp}'";
        }
        catch (JsonException)
        {
            return "(payload was not valid JSON)";
        }

        static string? Read(JsonElement element, string name) =>
            element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() is { Length: > 200 } s ? s[..200] : value.GetString()
                : null;
    }
}
