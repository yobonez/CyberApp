using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using CyberApp.Shared.DTO;
using CyberApp.Tests.Support;

namespace CyberApp.Tests.Integration;

/// <summary>Admin user management, alerts, honeytokens (exercises 1-3), kept compact.</summary>
[Collection("api")]
public class AdminAlertsAuditTests(MainFixture fx) : ApiTestBase(fx.Factory)
{
    [DbFact]
    public async Task Only_administrators_reach_the_admin_endpoints_and_denials_are_audited()
    {
        var (_, name, _, reader) = await NewReaderAsync();
        var denied = await ProblemAsync(await GetAsync("/api/Admin/users", reader.AccessToken));
        Assert.Equal(HttpStatusCode.Forbidden, denied.Status);
        Assert.Equal("auth.forbidden", denied.Code);
        Assert.Equal(HttpStatusCode.Forbidden, (await PutAsync("/api/Admin/settings", new { sequenceValidatorEnabled = false, passwordValidityDays = 1, inactivityTimeoutMinutes = 1, maxFailedLoginAttempts = 1 }, reader.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/Articles/mine", reader.AccessToken)).StatusCode); // readers cannot write

        var admin = await AdminAsync();
        Assert.True((await AuditAsync(admin.AccessToken, user: name, action: "ACCESS_DENIED")).Total >= 3);
    }

    [DbFact]
    public async Task Admin_can_edit_block_unblock_and_delete_users_with_guard_rails()
    {
        var admin = await AdminAsync();
        var (email, _, id, reader) = await NewReaderAsync();

        // edit: user name + role
        var newName = NewName();
        var updated = await ReadAsync<AdminUserDto>(await PutAsync($"/api/Admin/users/{id}", new { userName = newName, email, role = "Redactor" }, admin.AccessToken));
        Assert.Equal("Redactor", updated.Role);
        Assert.Equal(newName, updated.UserName);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/api/Auth/me", reader.AccessToken)).StatusCode); // roles changed -> sessions void

        // block: sessions die, correct password is refused with a clear message, wrong one stays generic
        var session = await LoginAsync(email, Pass1);
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync($"/api/Admin/users/{id}/block", token: admin.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/api/Auth/me", session.AccessToken)).StatusCode);
        Assert.Equal("auth.account_blocked", (await ProblemAsync(await LoginRawAsync(email, Pass1))).Code);
        Assert.Equal("auth.invalid_credentials", (await ProblemAsync(await LoginRawAsync(email, "wrong-password-xyz"))).Code);
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync($"/api/Admin/users/{id}/unblock", token: admin.AccessToken)).StatusCode);
        Assert.False(string.IsNullOrEmpty((await LoginAsync(email, Pass1)).AccessToken));

        // delete
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync($"/api/Admin/users/{id}", admin.AccessToken)).StatusCode);
        Assert.Equal("auth.invalid_credentials", (await ProblemAsync(await LoginRawAsync(email, Pass1))).Code);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync($"/api/Admin/users/{id}", admin.AccessToken)).StatusCode);

        // guard rails: nobody acts on themselves; the fixed ADMIN account is untouchable
        var me = await ReadAsync<CurrentUserDto>(await GetAsync("/api/Auth/me", admin.AccessToken));
        Assert.Equal("operation.not_allowed", (await ProblemAsync(await DeleteAsync($"/api/Admin/users/{me.Id}", admin.AccessToken))).Code);
        var second = await CreateUserAsync("Administrator");
        Assert.Equal("operation.not_allowed", (await ProblemAsync(await PostAsync($"/api/Admin/users/{me.Id}/block", token: second.Session.AccessToken))).Code);
        Assert.Equal("operation.not_allowed", (await ProblemAsync(await DeleteAsync($"/api/Admin/users/{me.Id}", second.Session.AccessToken))).Code);

        // the changes are in the audit log
        foreach (var action in new[] { "USER_UPDATED", "ROLE_CHANGED", "USER_BLOCKED", "USER_UNBLOCKED", "USER_DELETED" })
            Assert.True((await AuditAsync(admin.AccessToken, action: action)).Total >= 1, action);
    }

    [DbFact]
    public async Task Admin_settings_are_validated_persisted_and_audited()
    {
        var admin = await AdminAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await PutAsync("/api/Admin/settings", new { sequenceValidatorEnabled = true, passwordValidityDays = 90, inactivityTimeoutMinutes = 0, maxFailedLoginAttempts = 5 }, admin.AccessToken)).StatusCode);

        await SetSettingsAsync(admin.AccessToken, validityDays: 45, inactivityMinutes: 20);
        try
        {
            var settings = await ReadAsync<SecuritySettingsDto>(await GetAsync("/api/Admin/settings", admin.AccessToken));
            Assert.Equal(45, settings.PasswordValidityDays);
            Assert.Equal(20, settings.InactivityTimeoutMinutes);
            var rows = await AuditAsync(admin.AccessToken, action: "SETTINGS_CHANGED");
            Assert.Contains(rows.Items, r => r.Description.Contains("PasswordValidityDays 90->45"));
        }
        finally { await SetSettingsAsync(admin.AccessToken, validityDays: 90, inactivityMinutes: 15); }
    }

    [DbFact]
    public async Task Five_failed_logins_and_a_night_login_raise_alerts_for_the_admin_panel_and_discord()
    {
        var (email, name, _, _) = await NewReaderAsync();
        for (var i = 0; i < 5; i++)
            await LoginRawAsync(email, "wrong-password-" + i);

        var admin = await AdminAsync();
        var alerts = await AlertsAsync(admin.AccessToken);
        var brute = Assert.Single(alerts, a => a.Type == "BruteForce" && a.Message.Contains(email.ToLowerInvariant()));
        Assert.Contains(alerts, a => a.Type == "NightLogin" && a.UserName == "admin.adminowski");   // the test config makes every hour "night"
        Assert.Contains(Factory.Discord.All, a => a.Id == brute.Id);
        Assert.True((await AuditAsync(admin.AccessToken, action: "ALERT")).Total >= 2);        // alerts are also in the audit log

        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync($"/api/Admin/alerts/{brute.Id}/acknowledge", token: admin.AccessToken)).StatusCode);
        Assert.DoesNotContain(await ReadAsync<List<AlertDto>>(await GetAsync("/api/Admin/alerts?onlyUnacknowledged=true&take=200", admin.AccessToken)), a => a.Id == brute.Id);
        _ = name;
    }

    [DbFact]
    public async Task Honeytokens_trap_account_article_and_canary_webhook()
    {
        var admin = await AdminAsync();

        // 1. trap account: any attempt is an incident, nobody gets a session, it is invisible in the user list
        var trap = await ProblemAsync(await LoginRawAsync("backup.admin@cyberapp.local", "Winter2025!Backup#Admin"));
        Assert.Equal("auth.invalid_credentials", trap.Code);
        Assert.Contains(await AlertsAsync(admin.AccessToken), a => a.Type == "HoneypotAccount" && a.Severity == "Critical");
        Assert.True((await AuditAsync(admin.AccessToken, action: "HONEYTOKEN_ACCOUNT")).Total >= 1);
        Assert.DoesNotContain("backup.admin", await (await GetAsync("/api/Admin/users", admin.AccessToken)).Content.ReadAsStringAsync());
        Assert.Contains(Factory.Emails.All, e => e.Content.Contains("Winter2025!Backup#Admin"));   // the "leak" mail

        // 2. trap article: hidden from the feed, reading it is an incident
        var feed = await (await GetAsync("/api/Articles?pageSize=50")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("internal-backup-recovery-runbook", feed);
        Assert.Contains("passwords-should-be-long", feed.Replace("why-passwords-should-be-long", "passwords-should-be-long")); // seeded articles are listed
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/Articles/internal-backup-recovery-runbook")).StatusCode);
        Assert.Contains(await AlertsAsync(admin.AccessToken), a => a.Type == "HoneypotArticle");

        // 3. canarytokens.org webhook: wrong secret = 404, right secret = incident
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync("/api/Canary/wrong-secret", new { memo = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync($"/api/Canary/{ApiFactory.WebhookSecret}", new { memo = "article token", additional_data = new { src_ip = "203.0.113.9" } })).StatusCode);
        Assert.Contains(await AlertsAsync(admin.AccessToken), a => a.Type == "CanaryToken" && a.Message.Contains("article token"));
    }

    [DbFact]
    public async Task Audit_log_viewer_export_and_integrity_verification_detect_tampering()
    {
        var admin = await AdminAsync();
        await LoginRawAsync("x@example.test\nFAKE,ROW", "bad");   // log injection attempt

        // viewer with filters
        var failed = await AuditAsync(admin.AccessToken, action: "LOGIN_FAILED", result: "FAILURE");
        Assert.All(failed.Items, i => { Assert.Equal("LOGIN_FAILED", i.Action); Assert.Equal(40, i.Sha1.Length); });
        Assert.DoesNotContain(failed.Items, i => i.Description.Contains('\n'));

        // log is intact; verification and export are themselves logged
        var ok = await ReadAsync<AuditVerificationDto>(await PostAsync("/api/Admin/audit-logs/verify", token: admin.AccessToken));
        Assert.True(ok.IsIntact, string.Join(";", ok.Findings.Select(f => f.Detail)));
        var export = await GetAsync("/api/Admin/audit-logs/export?action=LOGIN_FAILED", admin.AccessToken);
        Assert.Equal("text/csv", export.Content.Headers.ContentType!.MediaType);
        Assert.StartsWith("Seq,TimestampUtc,User,Ip,Host,Action,Description,Result,Sha1", await export.Content.ReadAsStringAsync());
        Assert.True((await AuditAsync(admin.AccessToken, action: "AUDIT_EXPORT")).Total >= 1);
        Assert.True((await AuditAsync(admin.AccessToken, action: "AUDIT_VERIFY", result: "SUCCESS")).Total >= 1);

        // nobody can edit/delete the log through the API
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await DeleteAsync("/api/Admin/audit-logs", admin.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await PutAsync("/api/Admin/audit-logs", new { }, admin.AccessToken)).StatusCode);

        // tamper with the file by hand: change one row, delete another
        var lines = File.ReadAllLines(Factory.AuditFilePath).ToList();
        lines[3] = lines[3].Replace("2026-", "2025-");   // alter the content of one row
        lines.RemoveAt(6);
        File.WriteAllLines(Factory.AuditFilePath, lines, new UTF8Encoding(false));

        var bad = await ReadAsync<AuditVerificationDto>(await PostAsync("/api/Admin/audit-logs/verify", token: admin.AccessToken));
        Assert.False(bad.IsIntact);
        Assert.Contains(bad.Findings, f => f.Kind == "HashMismatch" && f.Line == 4);
        Assert.Contains(bad.Findings, f => f.Kind == "SequenceGap");
        Assert.True((await AuditAsync(admin.AccessToken, action: "AUDIT_VERIFY", result: "FAILURE")).Total >= 1);
    }
}

[Collection("ip")]
public class IpLimitTests : ApiTestBase, IClassFixture<IpLimitTests.IpFixture>
{
    public sealed class IpFixture : IDisposable
    {
        public ApiFactory Factory { get; } = new(new() { ["LoginProtection:IpMaxFailedAttempts"] = "6" });
        public void Dispose() => Factory.Dispose();
    }

    public IpLimitTests(IpFixture fx) : base(fx.Factory) { }

    [DbFact]
    public async Task One_ip_trying_many_accounts_is_blocked_regardless_of_the_login_name()
    {
        for (var i = 0; i < 6; i++)
            await LoginRawAsync($"spray{i}@example.test", "Summer2025!");   // password spraying: one password, many accounts

        // even a valid login from this address is refused now
        var blocked = await ProblemAsync(await LoginRawAsync(AdminEmail, AdminPassword));
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.Status);
        Assert.Equal("auth.locked", blocked.Code);
        Assert.True(blocked.RetryAfterSeconds > 0);

        var rows = await Factory.Services.GetRequiredService<CyberApp.ApplicationService.Interfaces.Service.IAuditLogStore>()
            .QueryAsync(new(Action: "IP_BLOCKED"), 1, 10);
        Assert.Equal(1, rows.Total);
    }
}
