using System.Net;
using CyberApp.Shared.DTO;
using CyberApp.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Tests.Integration;

/// <summary>Exercise 1 (tasks 1, 7) and exercise 2 (lockout, honeypot field, CAPTCHA).</summary>
[Collection("api")]
public class LoginAndSessionTests(MainFixture fx) : ApiTestBase(fx.Factory)
{
    // ------------------------------------------------------------------ login

    [DbFact]
    public async Task Seeded_administrator_can_sign_in_and_gets_roles_and_tokens()
    {
        var session = await AdminAsync();

        Assert.False(string.IsNullOrEmpty(session.AccessToken));
        Assert.False(string.IsNullOrEmpty(session.RefreshToken));
        Assert.Contains("Administrator", session.Roles);
        Assert.False(session.MustChangePassword);
        Assert.Equal(15, session.InactivityTimeoutMinutes);
    }

    [DbFact]
    public async Task Wrong_password_and_unknown_account_give_the_same_polish_message()
    {
        var wrongPassword = await ProblemAsync(await LoginRawAsync(AdminEmail, "definitely-the-wrong-password"));
        var unknownAccount = await ProblemAsync(await LoginRawAsync("nobody@example.test", "definitely-the-wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.Status);
        Assert.Equal("auth.invalid_credentials", wrongPassword.Code);
        Assert.Equal("Login lub hasło niepoprawne", wrongPassword.Detail);

        // Nothing in the response tells the two apart.
        Assert.Equal(wrongPassword.Status, unknownAccount.Status);
        Assert.Equal(wrongPassword.Code, unknownAccount.Code);
        Assert.Equal(wrongPassword.Detail, unknownAccount.Detail);
    }

    [DbFact]
    public async Task Errors_have_a_stable_shape_and_never_leak_internals()
    {
        var missingField = await PostAsync("/api/Auth", new { turnstileToken = "ok", password = "x" });
        var problem = await ProblemAsync(missingField);
        Assert.Equal(HttpStatusCode.BadRequest, problem.Status);
        Assert.Equal("validation.failed", problem.Code);

        var notFound = await GetAsync("/api/does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

        var anonymous = await GetAsync("/api/Articles/mine");
        var unauthorized = await ProblemAsync(anonymous);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.Status);
        Assert.Equal("auth.unauthenticated", unauthorized.Code);
        Assert.DoesNotContain("Exception", unauthorized.Root.ToString());
        Assert.DoesNotContain("   at ", unauthorized.Root.ToString());
    }

    // ------------------------------------------------------------------ CAPTCHA

    [DbFact]
    public async Task Forms_without_a_valid_captcha_token_are_rejected()
    {
        var login = await ProblemAsync(await PostAsync("/api/Auth", LoginBody(AdminEmail, AdminPassword, token: "")));
        Assert.Equal(HttpStatusCode.Forbidden, login.Status);
        Assert.Equal("captcha.failed", login.Code);

        var badToken = await ProblemAsync(await PostAsync("/api/Auth", LoginBody(AdminEmail, AdminPassword, token: "forged")));
        Assert.Equal("captcha.failed", badToken.Code);

        var session = await AdminAsync();
        var change = await ProblemAsync(await ChangePasswordRawAsync(session.AccessToken, AdminPassword, Pass2, captcha: "forged"));
        Assert.Equal("captcha.failed", change.Code);

        var forgot = await ProblemAsync(await PostAsync("/api/Auth/forgotPassword", new { email = AdminEmail, turnstileToken = "forged" }));
        Assert.Equal("captcha.failed", forgot.Code);

        var reset = await ProblemAsync(await PostAsync("/api/Auth/sendResetPassword",
            new { email = AdminEmail, resetCode = "x", newPassword = Pass2, confirmNewPassword = Pass2, turnstileToken = "forged" }));
        Assert.Equal("captcha.failed", reset.Code);

        var register = await ProblemAsync(await PostAsync("/api/Auth/register",
            new { email = "a@example.test", username = "capt", password = Pass1, turnstileToken = "forged" }));
        Assert.Equal("captcha.failed", register.Code);

        var admin = await AdminAsync();
        var audit = await AuditAsync(admin.AccessToken, action: "CAPTCHA_FAILED");
        Assert.True(audit.Total >= 6);
    }

    // ------------------------------------------------------------------ lockout

    [DbFact]
    public async Task Account_locks_for_fifteen_minutes_after_five_failed_logins_and_reports_the_remaining_time()
    {
        var (email, name, _, _) = await NewReaderAsync();

        for (var i = 1; i <= 4; i++)
        {
            var failed = await ProblemAsync(await LoginRawAsync(email, "wrong-password-" + i));
            Assert.Equal(HttpStatusCode.Unauthorized, failed.Status);
            Assert.Equal("auth.invalid_credentials", failed.Code);
        }

        var locked = await ProblemAsync(await LoginRawAsync(email, "wrong-password-5"));
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.Status);
        Assert.Equal("auth.locked", locked.Code);
        Assert.InRange(locked.RetryAfterSeconds!.Value, 14 * 60, 15 * 60);

        // Even the correct password does not get through while the lock lasts.
        var stillLocked = await ProblemAsync(await LoginRawAsync(email, Pass1));
        Assert.Equal("auth.locked", stillLocked.Code);
        Assert.InRange(stillLocked.RetryAfterSeconds!.Value, 14 * 60, 15 * 60);

        var admin = await AdminAsync();
        var user = await FindUserAsync(admin.AccessToken, email);
        Assert.True(user.IsLockedOut);

        var lockRows = await AuditAsync(admin.AccessToken, user: name, action: "ACCOUNT_LOCKED");
        Assert.Single(lockRows.Items);

        // An administrator can lift the lock.
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync($"/api/Admin/users/{user.Id}/unblock", token: admin.AccessToken)).StatusCode);
        Assert.False(string.IsNullOrEmpty((await LoginAsync(email, Pass1)).AccessToken));
    }

    [DbFact]
    public async Task Unknown_login_names_are_locked_exactly_like_real_ones()
    {
        var email = $"ghost{Random.Shared.Next(100000, 999999)}@example.test";

        for (var i = 1; i <= 4; i++)
            Assert.Equal("auth.invalid_credentials", (await ProblemAsync(await LoginRawAsync(email, "wrong-password-" + i))).Code);

        var locked = await ProblemAsync(await LoginRawAsync(email, "wrong-password-5"));
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.Status);
        Assert.Equal("auth.locked", locked.Code);
    }

    [DbFact]
    public async Task Failed_login_limit_is_an_admin_setting()
    {
        var admin = await AdminAsync();
        await SetSettingsAsync(admin.AccessToken, maxFailed: 3);
        try
        {
            var (email, _, _, _) = await NewReaderAsync();
            Assert.Equal("auth.invalid_credentials", (await ProblemAsync(await LoginRawAsync(email, "nope-1"))).Code);
            Assert.Equal("auth.invalid_credentials", (await ProblemAsync(await LoginRawAsync(email, "nope-2"))).Code);
            Assert.Equal("auth.locked", (await ProblemAsync(await LoginRawAsync(email, "nope-3"))).Code);
        }
        finally
        {
            await SetSettingsAsync(admin.AccessToken, maxFailed: 5);
        }
    }

    [DbFact]
    public async Task Successful_login_resets_the_failure_counter()
    {
        var (email, _, _, _) = await NewReaderAsync();
        for (var i = 0; i < 4; i++)
            await LoginRawAsync(email, "wrong-" + i);

        await LoginAsync(email, Pass1);               // resets the counter
        for (var i = 0; i < 4; i++)
            Assert.Equal("auth.invalid_credentials", (await ProblemAsync(await LoginRawAsync(email, "again-" + i))).Code);
    }

    // ------------------------------------------------------------------ honeypot field

    [DbFact]
    public async Task Filling_the_hidden_field_marks_the_client_as_a_bot_even_with_correct_credentials()
    {
        var response = await LoginRawAsync(AdminEmail, AdminPassword, website: "http://spam.example");
        var problem = await ProblemAsync(response);

        // The bot is answered exactly like a wrong password ...
        Assert.Equal(HttpStatusCode.Unauthorized, problem.Status);
        Assert.Equal("auth.invalid_credentials", problem.Code);

        // ... but the incident is recorded and alerted.
        var admin = await AdminAsync();
        Assert.True((await AuditAsync(admin.AccessToken, action: "BOT_DETECTED")).Total >= 1);
        Assert.Contains(await AlertsAsync(admin.AccessToken), a => a.Type == "BotDetected");
    }

    // ------------------------------------------------------------------ sessions

    [DbFact]
    public async Task Refresh_rotates_the_token_and_reuse_of_an_old_one_revokes_the_session()
    {
        var (email, name, _, first) = await NewReaderAsync();
        var session = await LoginAsync(email, Pass1);

        var rotated = await ReadAsync<LoginResponseDto>(await PostAsync("/api/Auth/refresh", new { refreshToken = session.RefreshToken }));
        Assert.NotEqual(session.RefreshToken, rotated.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/Auth/me", rotated.AccessToken)).StatusCode);

        // Presenting the already-used refresh token again = stolen token: the whole session dies.
        var reuse = await ProblemAsync(await PostAsync("/api/Auth/refresh", new { refreshToken = session.RefreshToken }));
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.Status);
        Assert.Equal("auth.session_expired", reuse.Code);

        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/api/Auth/me", rotated.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await PostAsync("/api/Auth/refresh", new { refreshToken = rotated.RefreshToken })).StatusCode);

        var admin = await AdminAsync();
        Assert.True((await AuditAsync(admin.AccessToken, user: name, action: "REFRESH_TOKEN_REUSE")).Total >= 1);
        Assert.Contains(await AlertsAsync(admin.AccessToken), a => a.Type == "RefreshTokenReuse");
        Assert.NotNull(first);
    }

    [DbFact]
    public async Task Garbage_refresh_tokens_are_rejected()
    {
        foreach (var token in new[] { "x", "a.b", new string('a', 32) + ".nope", "../../etc/passwd" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("/api/Auth/refresh", new { refreshToken = token })).StatusCode);
    }

    [DbFact]
    public async Task Logout_voids_the_session_immediately_and_is_audited()
    {
        var (_, name, _, session) = await NewReaderAsync();
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/Auth/me", session.AccessToken)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync("/api/Auth/logout", token: session.AccessToken)).StatusCode);

        var after = await ProblemAsync(await GetAsync("/api/Auth/me", session.AccessToken));
        Assert.Equal(HttpStatusCode.Unauthorized, after.Status);
        Assert.Equal("auth.session_expired", after.Code);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("/api/Auth/refresh", new { refreshToken = session.RefreshToken })).StatusCode);

        var admin = await AdminAsync();
        Assert.Single((await AuditAsync(admin.AccessToken, user: name, action: "LOGOUT")).Items);
    }

    [DbFact]
    public async Task Session_is_voided_after_the_configured_inactivity()
    {
        var admin = await AdminAsync();
        await SetSettingsAsync(admin.AccessToken, inactivityMinutes: 1);
        try
        {
            var (email, name, _, _) = await NewReaderAsync();
            var session = await LoginAsync(email, Pass1);
            Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/Auth/me", session.AccessToken)).StatusCode);

            // Pretend the user was idle for five minutes.
            var sid = Sid(session.AccessToken);
            await WithDbAsync(async db =>
            {
                var s = await db.UserSessions.FindAsync(sid);
                s!.LastActivityAt = DateTime.UtcNow.AddMinutes(-5);
                await db.SaveChangesAsync();
            });
            using (var scope = Scope())
                scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>().Remove($"session:{sid}");

            var expired = await ProblemAsync(await GetAsync("/api/Auth/me", session.AccessToken));
            Assert.Equal(HttpStatusCode.Unauthorized, expired.Status);
            Assert.Equal("auth.session_expired", expired.Code);

            // Neither can the refresh token revive it.
            Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("/api/Auth/refresh", new { refreshToken = session.RefreshToken })).StatusCode);
            Assert.True((await AuditAsync(admin.AccessToken, user: name, action: "SESSION_EXPIRED")).Total >= 1);
        }
        finally
        {
            await SetSettingsAsync(admin.AccessToken, inactivityMinutes: 15);
        }
    }

    [DbFact]
    public async Task Activity_keeps_a_session_alive()
    {
        var admin = await AdminAsync();
        await SetSettingsAsync(admin.AccessToken, inactivityMinutes: 1);
        try
        {
            var (email, _, _, _) = await NewReaderAsync();
            var session = await LoginAsync(email, Pass1);
            var sid = Sid(session.AccessToken);

            // 50 seconds of inactivity is fine, and the next request resets the clock.
            using (var scope = Scope())
            {
                var cache = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>();
                Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/Auth/me", session.AccessToken)).StatusCode);
                await WithDbAsync(async db =>
                {
                    var s = await db.UserSessions.FindAsync(sid);
                    s!.LastActivityAt = DateTime.UtcNow.AddSeconds(-50);
                    await db.SaveChangesAsync();
                });
                cache.Remove($"session:{sid}");
            }

            Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/Auth/me", session.AccessToken)).StatusCode);
        }
        finally
        {
            await SetSettingsAsync(admin.AccessToken, inactivityMinutes: 15);
        }
    }
}
