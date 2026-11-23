using System.Net.Http.Json;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Shared.DTO;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberApp.ApplicationService.Services;

/// <summary>Forwards alerts to a Discord channel webhook (embed message). Best effort: never throws.</summary>
public sealed class DiscordWebhookService(
    HttpClient httpClient,
    IOptions<DiscordWebhookOptions> options,
    ILogger<DiscordWebhookService> logger) : IDiscordWebhookService
{
    public async Task SendAsync(AlertDto alert)
    {
        var config = options.Value;
        if (!config.Enabled || !DiscordWebhookOptions.TryGetValidUri(config.WebhookUrl, out var uri) || uri is null)
            return;

        var fields = new List<object>
        {
            new { name = "Severity", value = alert.Severity, inline = true },
            new { name = "Type", value = alert.Type, inline = true }
        };
        if (!string.IsNullOrWhiteSpace(alert.UserName))
            fields.Add(new { name = "User", value = Truncate(Escape(alert.UserName), 1000), inline = true });
        if (!string.IsNullOrWhiteSpace(alert.Ip))
            fields.Add(new { name = "IP", value = Truncate(Escape(alert.Ip), 1000), inline = true });

        var payload = new
        {
            username = "CyberApp Security",
            // Alert text can contain attacker-controlled data: never let it ping @everyone / roles / users.
            allowed_mentions = new { parse = Array.Empty<string>() },
            embeds = new[]
            {
                new
                {
                    title = Truncate($"Security alert: {alert.Type}", 250),
                    description = Truncate(Escape(alert.Message), 3900),
                    color = ColorOf(alert.Severity),
                    timestamp = alert.CreatedAtUtc.ToUniversalTime().ToString("O"),
                    fields
                }
            }
        };

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var response = await httpClient.PostAsJsonAsync(uri, payload, cts.Token);
            if (!response.IsSuccessStatusCode)
                logger.LogWarning("Discord webhook returned HTTP {StatusCode} for alert {AlertId}.", (int)response.StatusCode, alert.Id);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not deliver alert {AlertId} to the Discord webhook.", alert.Id);
        }
    }

    private static int ColorOf(string severity) => severity switch
    {
        "Critical" => 0xE74C3C,
        "High" => 0xE67E22,
        "Medium" => 0xF1C40F,
        _ => 0x3498DB
    };

    private static string Escape(string text)
    {
        var chars = new System.Text.StringBuilder(text.Length + 8);
        foreach (var c in text)
        {
            if (c is '\\' or '*' or '_' or '~' or '`' or '|' or '>' or '[' or ']' or '(' or ')' or '#')
                chars.Append('\\');
            chars.Append(c);
            if (c == '@')
                chars.Append('\u200b');
        }

        return chars.ToString();
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "\u2026";
}
