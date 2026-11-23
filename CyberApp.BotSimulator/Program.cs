// Exercise 2, task 6: a script that plays a bot against OUR OWN CyberApp API and reports which protections fired.
// Only ever point it at your own instance.
//
//   dotnet run --project CyberApp.BotSimulator -- --url https://localhost:7081 --admin-password "<seed admin password>"
//
// Setup: run the API with Cloudflare's always-passing TEST keys so the bot can get past the CAPTCHA step to reach
// the other defences (https://developers.cloudflare.com/turnstile/troubleshooting/testing/):
//   Turnstile:SiteKey   = 1x00000000000000000000AA
//   Turnstile:SecretKey = 1x0000000000000000000000000000000AA     (accepts the dummy token below)
// The admin account is used ONLY at the end to read the audit log as evidence of what the server detected.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

var options = args.Chunk(2).Where(p => p.Length == 2).ToDictionary(p => p[0].TrimStart('-'), p => p[1]);
string Opt(string name, string fallback) => options.TryGetValue(name, out var v) ? v : fallback;

var baseUrl = Opt("url", "https://localhost:7081");
var dummyToken = Opt("captcha-token", "XXXX.DUMMY.TOKEN.XXXX");
var adminEmail = Opt("admin-email", "admin@test.pl");
var adminPassword = Opt("admin-password", "!Harbour-Quartz-Lantern-2025");

using var http = new HttpClient(new HttpClientHandler
{
    // local development certificate only
    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
}) { BaseAddress = new Uri(baseUrl) };

var startedUtc = DateTime.UtcNow;
var results = new List<(string Attack, string Observed, string Protection, string Action)>();

async Task<(HttpStatusCode Status, string Code, int? RetryAfter)> LoginAsync(string email, string password, string? captcha = null, string? hidden = null)
{
    var response = await http.PostAsJsonAsync("/api/Auth", new { turnstileToken = captcha ?? dummyToken, email, password, website = hidden });
    var body = await response.Content.ReadAsStringAsync();
    string code = response.IsSuccessStatusCode ? "ok" : "?";
    int? retry = null;
    try
    {
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("code", out var c)) code = c.GetString() ?? code;
        if (doc.RootElement.TryGetProperty("retryAfterSeconds", out var r)) retry = r.GetInt32();
    }
    catch (JsonException) { /* not JSON */ }
    return (response.StatusCode, code, retry);
}

// ---- evidence channel: sign in as admin BEFORE the attacks (the IP may get blocked later)
string? adminToken = null;
var adminLogin = await http.PostAsJsonAsync("/api/Auth", new { turnstileToken = dummyToken, email = adminEmail, password = adminPassword });
if (adminLogin.IsSuccessStatusCode)
    adminToken = JsonDocument.Parse(await adminLogin.Content.ReadAsStringAsync()).RootElement.GetProperty("accessToken").GetString();
else
    Console.WriteLine("(!) Could not sign in as admin - the 'server evidence' column will be empty. Pass --admin-password.\n");

Console.WriteLine($"Bot simulation against {baseUrl}\n");

// 1. no CAPTCHA token at all
var r1 = await LoginAsync("karol@test.pl", "Password1!", captcha: "");
results.Add(("1. Bot posts the login form without a CAPTCHA token", $"HTTP {(int)r1.Status} {r1.Code}", "CAPTCHA (Turnstile verified on the server)", "CAPTCHA_FAILED"));

// 2. bot fills every field, including the hidden one
var r2 = await LoginAsync("karol@test.pl", "Password1!", hidden: "http://spam.example");
results.Add(("2. Bot fills the hidden honeypot field", $"HTTP {(int)r2.Status} {r2.Code} (looks like a normal failure)", "Honeypot form field", "BOT_DETECTED"));

// 3. brute force: many passwords against ONE account
(HttpStatusCode Status, string Code, int? RetryAfter) last = default;
var attempts = 0;
foreach (var guess in new[] { "123456", "password", "qwerty123", "letmein", "admin123", "iloveyou", "monkey", "dragon" })
{
    attempts++;
    last = await LoginAsync("karol@test.pl", guess);
    if (last.Code == "auth.locked") break;
}
results.Add(("3. Brute force: password list against one account", $"locked after {attempts} attempts: HTTP {(int)last.Status} {last.Code}, wait {last.RetryAfter}s", "Account lockout (limit + 15 min)", "ACCOUNT_LOCKED"));

// 4. someone uses the credentials found in the planted "leak" e-mail
var r4 = await LoginAsync("backup.admin@cyberapp.local", "Winter2025!Backup#Admin");
results.Add(("4. Bot logs in with the leaked trap-account credentials", $"HTTP {(int)r4.Status} {r4.Code} (no session)", "Honeytoken account (Canarytoken-style trap)", "HONEYTOKEN_ACCOUNT"));

// 5. password spraying: ONE password across many accounts, from one IP
var blockedAfter = 0;
for (var i = 1; i <= 40 && blockedAfter == 0; i++)
{
    var r = await LoginAsync($"user{i}@example.test", "Summer2025!");
    if (r.Code == "auth.locked") blockedAfter = i;
}
results.Add(("5. Password spraying: one password, 40 different accounts", blockedAfter > 0 ? $"blocked at attempt {blockedAfter}" : "NOT blocked", "Per-IP attempt limit (independent of login name)", "IP_BLOCKED"));

// ---- evidence from the server's audit log
async Task<int> CountAsync(string action)
{
    if (adminToken is null) return -1;
    using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/Admin/audit-logs?action={action}&from={Uri.EscapeDataString(startedUtc.ToString("O"))}&pageSize=1");
    request.Headers.Authorization = new("Bearer", adminToken);
    using var response = await http.SendAsync(request);
    return response.IsSuccessStatusCode ? JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("total").GetInt32() : -1;
}

Console.WriteLine($"{"Attack",-62} {"What the bot saw",-62} {"Protection that fired",-48} Audit rows");
Console.WriteLine(new string('-', 190));
foreach (var (attack, observed, protection, action) in results)
{
    var count = await CountAsync(action);
    Console.WriteLine($"{attack,-62} {observed,-62} {protection,-48} {action}: {(count < 0 ? "n/a" : count)}");
}

Console.WriteLine("\nAlso check the admin panel (Security tab): the bot activity raised alerts, and the IP/lock events are in the audit log.");
