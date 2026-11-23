using CyberApp.ApplicationService.Interfaces.Service;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;

namespace CyberApp.Tests.Support;

/// <summary>
/// Boots the real API (Development: migrations + seed data) on a throw-away MySQL database with the CAPTCHA, e-mail
/// and Discord services replaced by fakes. Requires CYBERAPP_TEST_DB, e.g.
/// <c>Server=localhost;User=cyber;Password=cyberpass</c> (the user needs CREATE/DROP DATABASE).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string WebhookSecret = "test-webhook-secret";

    private readonly Dictionary<string, string> _overrides;

    public ApiFactory(Dictionary<string, string>? overrides = null)
    {
        _overrides = overrides ?? [];
        DatabaseName = $"cyberapp_it_{Guid.NewGuid():N}";
        AuditFilePath = Path.Combine(Path.GetTempPath(), $"{DatabaseName}.csv");
    }

    public string DatabaseName { get; }
    public string AuditFilePath { get; }
    public CapturingEmailService Emails { get; } = new();
    public CapturingDiscord Discord { get; } = new();

    public static string? ConnectionBase => Environment.GetEnvironmentVariable("CYBERAPP_TEST_DB");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        var settings = new Dictionary<string, string>
        {
            ["Connection:DbVersion"] = Environment.GetEnvironmentVariable("CYBERAPP_TEST_DB_VERSION") ?? "8.0.36-mysql",
            ["Connection:DbCredentials"] = $"{ConnectionBase};Database={DatabaseName}",
            ["Jwt:Issuer"] = "cyberapp-tests",
            ["Jwt:Audience"] = "cyberapp-tests",
            ["Jwt:ExpirationInMinutes"] = "10",
            ["Jwt:SecretKey"] = new string('k', 80),
            ["Turnstile:SiteKey"] = "test",
            ["Turnstile:SecretKey"] = "test",
            ["AuditLog:FilePath"] = AuditFilePath,
            ["AuditLog:ResolveHostnames"] = "false",
            ["Honeytokens:WebhookSecret"] = WebhookSecret,
            // Every successful login counts as "night" so the night-login rule can be asserted deterministically.
            ["Alerts:NightStart"] = "00:00",
            ["Alerts:NightEnd"] = "23:59",
            // The shared test client always comes from 127.0.0.1; keep the per-IP limit out of the way by default.
            ["LoginProtection:IpMaxFailedAttempts"] = "10000"
        };
        foreach (var (key, value) in _overrides)
            settings[key] = value;

        foreach (var (key, value) in settings)
            builder.UseSetting(key, value);

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ITurnstileService, FakeTurnstile>();
            services.AddSingleton<IEmailService>(Emails);
            services.AddSingleton<IDiscordWebhookService>(Discord);
        });
    }

    public HttpClient CreateApiClient() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;

        try
        {
            using var connection = new MySqlConnection(ConnectionBase);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = $"DROP DATABASE IF EXISTS `{DatabaseName}`";
            command.ExecuteNonQuery();
        }
        catch (Exception)
        {
            // best effort cleanup
        }

        try { File.Delete(AuditFilePath); } catch (Exception) { /* ignore */ }
    }
}

/// <summary>Skips an integration test unless CYBERAPP_TEST_DB points at a MySQL server.</summary>
public sealed class DbFactAttribute : FactAttribute
{
    public DbFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(ApiFactory.ConnectionBase))
            Skip = "Set CYBERAPP_TEST_DB (e.g. \"Server=localhost;User=cyber;Password=cyberpass\") to run the integration tests.";
    }
}
