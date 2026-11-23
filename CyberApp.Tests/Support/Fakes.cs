using System.Collections.Concurrent;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.DTO;

namespace CyberApp.Tests.Support;

public sealed record SentEmail(string To, string Subject, string Content);

/// <summary>Captures e-mails so tests can read one-time passwords and reset tokens.</summary>
public sealed class CapturingEmailService : IEmailService
{
    private readonly ConcurrentQueue<SentEmail> _sent = new();

    public void SendEmail(string toEmail, string subject, string content) => _sent.Enqueue(new SentEmail(toEmail, subject, content));

    public SentEmail? Last(string to) =>
        _sent.Reverse().FirstOrDefault(e => string.Equals(e.To, to, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<SentEmail> All => _sent.ToList();
}

/// <summary>Cloudflare is not reachable from tests: the token "ok" passes, everything else fails.</summary>
public sealed class FakeTurnstile : ITurnstileService
{
    public const string ValidToken = "ok";

    public Task<bool> VerifyTokenAsync(string token, CancellationToken cancellationToken = default) =>
        Task.FromResult(token == ValidToken);
}

public sealed class CapturingDiscord : IDiscordWebhookService
{
    private readonly ConcurrentQueue<AlertDto> _sent = new();

    public Task SendAsync(AlertDto alert)
    {
        _sent.Enqueue(alert);
        return Task.CompletedTask;
    }

    public IReadOnlyList<AlertDto> All => _sent.ToList();
}
