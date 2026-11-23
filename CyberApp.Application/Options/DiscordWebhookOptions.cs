using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>Alert forwarding to a Discord channel. Keep the URL in user-secrets: it is a bearer secret.</summary>
public sealed class DiscordWebhookOptions : IValidatableObject
{
    public const string Discord = "Discord";

    public bool Enabled { get; set; }

    public string? WebhookUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enabled)
            yield break;

        if (!TryGetValidUri(WebhookUrl, out _))
            yield return new ValidationResult(
                "Discord:WebhookUrl must be an https://discord.com/api/webhooks/... URL when Discord:Enabled is true.",
                [nameof(WebhookUrl)]);
    }

    /// <summary>Only genuine Discord webhook URLs are accepted (the URL comes from configuration, never from a request, but be strict anyway).</summary>
    public static bool TryGetValidUri(string? value, out Uri? uri)
    {
        uri = null;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var parsed))
            return false;

        var hostOk = parsed.Host is "discord.com" or "discordapp.com" or "ptb.discord.com" or "canary.discord.com";
        if (parsed.Scheme != Uri.UriSchemeHttps || !hostOk || !parsed.AbsolutePath.StartsWith("/api/webhooks/", StringComparison.Ordinal))
            return false;

        uri = parsed;
        return true;
    }
}
