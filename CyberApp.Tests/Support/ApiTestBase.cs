using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.RegularExpressions;
using CyberApp.Infrastructure.Persistence;
using CyberApp.Shared.DTO;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Tests.Support;

public sealed record ProblemInfo(HttpStatusCode Status, string Code, string Detail, JsonElement Root)
{
    public int? RetryAfterSeconds =>
        Root.TryGetProperty("retryAfterSeconds", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : null;
}

/// <summary>Small HTTP helpers shared by the integration tests.</summary>
public abstract class ApiTestBase(ApiFactory factory)
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Passphrases with no sequences, no common words, no repeated characters.
    public const string Pass1 = "granite-lantern-harvest-meadow";
    public const string Pass2 = "velvet-harbour-quartz-seventeen";
    public const string Pass3 = "copper-willow-thunder-ribbons";
    public const string Pass4 = "amber-falcon-orchard-whisper";
    public const string Pass5 = "marble-compass-juniper-voyage";

    public const string AdminEmail = "admin@test.pl";
    public const string AdminPassword = "!Harbour-Quartz-Lantern-2025";

    protected ApiFactory Factory { get; } = factory;
    protected HttpClient Client { get; } = factory.CreateApiClient();

    private static int _counter;
    protected static string NewName() => $"user{Interlocked.Increment(ref _counter)}x{Random.Shared.Next(1000, 9999)}";

    protected async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null, string? token = null, string? ip = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: Json);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    protected Task<HttpResponseMessage> PostAsync(string url, object? body = null, string? token = null) =>
        SendAsync(HttpMethod.Post, url, body ?? new { }, token);

    protected Task<HttpResponseMessage> GetAsync(string url, string? token = null) =>
        SendAsync(HttpMethod.Get, url, null, token);

    protected Task<HttpResponseMessage> PutAsync(string url, object body, string? token = null) =>
        SendAsync(HttpMethod.Put, url, body, token);

    protected Task<HttpResponseMessage> DeleteAsync(string url, string? token = null) =>
        SendAsync(HttpMethod.Delete, url, null, token);

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {(int)response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }

    protected static async Task<ProblemInfo> ProblemAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(text);
        var root = document.RootElement.Clone();
        var code = root.TryGetProperty("code", out var c) ? c.GetString() ?? "" : "";
        var detail = root.TryGetProperty("detail", out var d) ? d.GetString() ?? "" : "";
        return new ProblemInfo(response.StatusCode, code, detail, root);
    }

    // ------------------------------------------------------------------ auth helpers

    protected object LoginBody(string email, string password, string? website = null, string token = FakeTurnstile.ValidToken) =>
        new { turnstileToken = token, email, password, website };

    protected async Task<HttpResponseMessage> LoginRawAsync(string email, string password, string? website = null) =>
        await PostAsync("/api/Auth", LoginBody(email, password, website));

    protected async Task<LoginResponseDto> LoginAsync(string email, string password) =>
        await ReadAsync<LoginResponseDto>(await LoginRawAsync(email, password));

    protected async Task<LoginResponseDto> RegisterAsync(string email, string userName, string password) =>
        await ReadAsync<LoginResponseDto>(await PostAsync("/api/Auth/register",
            new { email, username = userName, password, turnstileToken = FakeTurnstile.ValidToken }));

    /// <summary>Registers a fresh reader and returns its address, user name and first session.</summary>
    protected async Task<(string Email, string UserName, string Id, LoginResponseDto Session)> NewReaderAsync(string password = Pass1)
    {
        var name = NewName();
        var email = $"{name}@example.test";
        var session = await RegisterAsync(email, name, password);
        return (email, name, Claim(session.AccessToken, "sub"), session);
    }

    protected async Task<LoginResponseDto> AdminAsync() => await LoginAsync(AdminEmail, AdminPassword);

    protected async Task<HttpResponseMessage> ChangePasswordRawAsync(string token, string oldPassword, string newPassword, string? confirm = null, string captcha = FakeTurnstile.ValidToken) =>
        await PostAsync("/api/Auth/changePassword",
            new { oldPassword, newPassword, confirmNewPassword = confirm ?? newPassword, turnstileToken = captcha }, token);

    protected async Task<List<AlertDto>> AlertsAsync(string adminToken) =>
        await ReadAsync<List<AlertDto>>(await GetAsync("/api/Admin/alerts?take=200", adminToken));

    protected async Task<AdminUserDto> FindUserAsync(string adminToken, string email)
    {
        var users = await ReadAsync<List<AdminUserDto>>(await GetAsync($"/api/Admin/users?search={Uri.EscapeDataString(email)}", adminToken));
        return users.Single(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
    }

    protected IServiceScope Scope() => Factory.Services.CreateScope();

    protected async Task WithDbAsync(Func<ApplicationDbContext, Task> action)
    {
        using var scope = Scope();
        await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    protected static string Sid(string jwt) => Claim(jwt, "sid");

    protected static string Claim(string jwt, string name)
    {
        var payload = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        using var doc = JsonDocument.Parse(Convert.FromBase64String(payload));
        return doc.RootElement.GetProperty(name).GetString()!;
    }

    /// <summary>The one-time password from the "one-time password" e-mail.</summary>
    protected static string OneTimePasswordFrom(SentEmail mail)
    {
        var match = Regex.Match(mail.Content, "<u>(.+?)</u>");
        Assert.True(match.Success, "No one-time password in e-mail: " + mail.Content);
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    /// <summary>Creates an account through the admin API, signs in with the one-time password and sets a real one.</summary>
    protected async Task<(string Email, string UserName, string Id, LoginResponseDto Session)> CreateUserAsync(string role, string password = Pass1)
    {
        var admin = await AdminAsync();
        var name = NewName();
        var email = $"{name}@example.test";
        var dto = await ReadAsync<AdminUserDto>(await PostAsync("/api/Admin/users", new { userName = name, email, role }, admin.AccessToken));

        var otp = OneTimePasswordFrom(Factory.Emails.Last(email)!);
        var first = await LoginAsync(email, otp);
        var changed = await ReadAsync<LoginResponseDto>(await ChangePasswordRawAsync(first.AccessToken, otp, password));
        return (email, name, dto.Id, changed);
    }

    protected async Task<AuditLogPageDto> AuditAsync(string adminToken, string? user = null, string? action = null, string? result = null)
    {
        var query = new List<string> { "pageSize=200" };
        if (user is not null) query.Add("user=" + Uri.EscapeDataString(user));
        if (action is not null) query.Add("action=" + Uri.EscapeDataString(action));
        if (result is not null) query.Add("result=" + Uri.EscapeDataString(result));
        return await ReadAsync<AuditLogPageDto>(await GetAsync("/api/Admin/audit-logs?" + string.Join("&", query), adminToken));
    }

    protected async Task SetSettingsAsync(string adminToken, bool? sequence = null, int? validityDays = null, int? inactivityMinutes = null, int? maxFailed = null)
    {
        var current = await ReadAsync<SecuritySettingsDto>(await GetAsync("/api/Admin/settings", adminToken));
        var response = await PutAsync("/api/Admin/settings", new
        {
            sequenceValidatorEnabled = sequence ?? current.SequenceValidatorEnabled,
            passwordValidityDays = validityDays ?? current.PasswordValidityDays,
            inactivityTimeoutMinutes = inactivityMinutes ?? current.InactivityTimeoutMinutes,
            maxFailedLoginAttempts = maxFailed ?? current.MaxFailedLoginAttempts
        }, adminToken);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    // ------------------------------------------------------------------ TOTP (RFC 6238, SHA-1, 6 digits, 30 s)

    public static string TotpCode(string base32Secret, DateTimeOffset? at = null)
    {
        var key = Base32Decode(base32Secret.Replace(" ", "").ToUpperInvariant());
        var counter = (ulong)((at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30);
        var counterBytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(counterBytes);

        var hash = HMACSHA1.HashData(key, counterBytes);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binary % 1_000_000).ToString("D6");
    }

    private static byte[] Base32Decode(string input)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var c in input.TrimEnd('='))
        {
            buffer = (buffer << 5) | alphabet.IndexOf(c);
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)((buffer >> bits) & 0xFF));
            }
        }

        return bytes.ToArray();
    }
}
