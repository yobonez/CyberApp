using System.Net;
using System.Text.Json;
using CyberApp.ApplicationService.Options;
using CyberApp.ApplicationService.Services;
using CyberApp.Shared.DTO;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CyberApp.Tests.Unit;

public class DiscordWebhookServiceTests
{
    private sealed class RecordingHandler(HttpStatusCode status = HttpStatusCode.NoContent) : HttpMessageHandler
    {
        public List<(Uri Uri, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!, request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken)));
            return new HttpResponseMessage(status);
        }
    }

    private const string Url = "https://discord.com/api/webhooks/123456789/abcdefghijklmnop";

    private static AlertDto Alert(string message = "5 failed logins") => new()
    {
        Id = 7, Type = "BruteForce", Severity = "High", Message = message,
        UserName = "jan", Ip = "10.0.0.5", CreatedAtUtc = DateTime.UtcNow
    };

    private static DiscordWebhookService Service(RecordingHandler handler, bool enabled = true, string? url = Url) =>
        new(new HttpClient(handler), Options.Create(new DiscordWebhookOptions { Enabled = enabled, WebhookUrl = url }),
            NullLogger<DiscordWebhookService>.Instance);

    [Fact]
    public async Task Sends_an_embed_to_the_configured_webhook()
    {
        var handler = new RecordingHandler();
        await Service(handler).SendAsync(Alert());

        var (uri, body) = Assert.Single(handler.Requests);
        Assert.Equal(Url, uri.ToString());

        using var json = JsonDocument.Parse(body);
        var embed = json.RootElement.GetProperty("embeds")[0];
        Assert.Contains("BruteForce", embed.GetProperty("title").GetString());
        Assert.Contains("5 failed logins", embed.GetProperty("description").GetString());
    }

    [Fact]
    public async Task Attacker_controlled_text_cannot_mention_everyone()
    {
        var handler = new RecordingHandler();
        await Service(handler).SendAsync(Alert("login as @everyone **bold** [x](http://evil)"));

        using var json = JsonDocument.Parse(handler.Requests[0].Body);
        // No mention types are parsed at all ...
        Assert.Equal(0, json.RootElement.GetProperty("allowed_mentions").GetProperty("parse").GetArrayLength());
        // ... and the text itself is escaped.
        var description = json.RootElement.GetProperty("embeds")[0].GetProperty("description").GetString()!;
        Assert.DoesNotContain("@everyone", description, StringComparison.Ordinal);
        Assert.Contains("\\*\\*bold\\*\\*", description);
    }

    [Fact]
    public async Task Does_nothing_when_disabled_or_when_the_url_is_not_a_discord_webhook()
    {
        var disabled = new RecordingHandler();
        await Service(disabled, enabled: false).SendAsync(Alert());
        Assert.Empty(disabled.Requests);

        foreach (var bad in new[] { "http://discord.com/api/webhooks/1/x", "https://evil.example/api/webhooks/1/x", "https://discord.com/other", "not a url", null })
        {
            var handler = new RecordingHandler();
            await Service(handler, url: bad).SendAsync(Alert());
            Assert.Empty(handler.Requests);
        }
    }

    [Fact]
    public async Task A_failing_webhook_never_throws()
    {
        await Service(new RecordingHandler(HttpStatusCode.InternalServerError)).SendAsync(Alert());
    }
}
