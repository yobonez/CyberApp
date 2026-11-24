using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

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


    // walidacja linków webhooka discord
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