using System.Net;
using System.Text.RegularExpressions;
using CyberApp.Shared.DTO;
using CyberApp.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Tests.Integration;

/// <summary>Exercise 1: password policy (variant 3), one-time password, forced change, history, validity days.</summary>
[Collection("api")]
public class PasswordTests(MainFixture fx) : ApiTestBase(fx.Factory)
{
    private async Task<ProblemInfo> RegisterRejectedAsync(string password)
    {
        var name = NewName();
        var response = await PostAsync("/api/Auth/register",
            new { email = $"{name}@example.test", username = name, password, turnstileToken = FakeTurnstile.ValidToken });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return await ProblemAsync(response);
    }

    private static string[] Errors(ProblemInfo problem, string field) =>
        problem.Root.GetProperty("errors").GetProperty(field).EnumerateArray().Select(e => e.GetString()!).ToArray();

    // ------------------------------------------------------------------ policy

    [DbFact]
    public async Task Minimum_length_is_fifteen_and_composition_rules_are_not_required()
    {
        var tooShort = await RegisterRejectedAsync("granite-lanter");        // 14 characters
        Assert.Equal("password.policy_violation", tooShort.Code);
        Assert.Contains(Errors(tooShort, "password"), e => e.Contains("15"));

        // 15+ lowercase letters and dashes only: accepted (NIST: length over composition).
        var session = await RegisterAsync($"{NewName()}@example.test", NewName(), "granite-lantern-harvest-meadow");
        Assert.False(string.IsNullOrEmpty(session.AccessToken));
    }

    [DbFact]
    public async Task Keyboard_sequences_and_ascending_runs_are_rejected_until_an_admin_switches_the_rule_off()
    {
        const string withRun = "tulips-abcd-in-the-garden";
        const string withKeyboardRow = "tulips-qwerty-in-the-garden";

        var rejected = await RegisterRejectedAsync(withRun);
        Assert.Equal("password.policy_violation", rejected.Code);
        Assert.Contains(Errors(rejected, "password"), e => e.Contains("sequences"));
        await RegisterRejectedAsync(withKeyboardRow);
        await RegisterRejectedAsync("tulips-1234-in-the-garden");

        var admin = await AdminAsync();
        await SetSettingsAsync(admin.AccessToken, sequence: false);
        try
        {
            Assert.False(string.IsNullOrEmpty((await RegisterAsync($"{NewName()}@example.test", NewName(), withRun)).AccessToken));
            Assert.False(string.IsNullOrEmpty((await RegisterAsync($"{NewName()}@example.test", NewName(), withKeyboardRow)).AccessToken));
        }
        finally
        {
            await SetSettingsAsync(admin.AccessToken, sequence: true);
        }

        await RegisterRejectedAsync("tulips-abcd-in-the-garden-again");   // switched back on, effective immediately
    }

    [DbFact]
    public async Task Common_passwords_and_context_words_are_rejected_by_the_nist_check()
    {
        foreach (var password in new[] { "passwordpassword123", "P@ssw0rd-P@ssw0rd", "iloveyouiloveyou" })
        {
            var problem = await RegisterRejectedAsync(password);
            Assert.Equal("password.policy_violation", problem.Code);
        }

        // Contains the account's own user name.
        var name = NewName();
        var response = await PostAsync("/api/Auth/register",
            new { email = $"{name}@example.test", username = name, password = $"my-{name}-secret-phrase", turnstileToken = "ok" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ------------------------------------------------------------------ one-time password

    [DbFact]
    public async Task One_time_password_is_four_words_works_once_and_forces_a_new_password_before_anything_else()
    {
        var admin = await AdminAsync();
        var name = NewName();
        var email = $"{name}@example.test";

        var created = await PostAsync("/api/Admin/users", new { userName = name, email, role = "Redactor" }, admin.AccessToken);
        var body = await created.Content.ReadAsStringAsync();
        Assert.True(created.IsSuccessStatusCode, body);

        // The one-time password only travels by e-mail; the API response does not contain it.
        var otp = OneTimePasswordFrom(Factory.Emails.Last(email)!);
        Assert.DoesNotContain(otp, body);
        Assert.Matches(@"^\p{L}+(-\p{L}+){3}$", otp);                 // 4 words joined by dashes
        Assert.Contains("24 hours", Factory.Emails.Last(email)!.Content);

        // Sign in with it: allowed, but restricted.
        var first = await LoginAsync(email, otp);
        Assert.True(first.MustChangePassword);
        Assert.Equal("temporary_password", first.PasswordChangeReason);
        Assert.Contains("Redactor", first.Roles);

        var blocked = await ProblemAsync(await GetAsync("/api/Articles/mine", first.AccessToken));
        Assert.Equal(HttpStatusCode.Forbidden, blocked.Status);
        Assert.Equal("auth.password_change_required", blocked.Code);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/Categories/../Admin/users", first.AccessToken)).StatusCode);

        var me = await ReadAsync<CurrentUserDto>(await GetAsync("/api/Auth/me", first.AccessToken));
        Assert.True(me.MustChangePassword);

        // The new password has to be typed twice, pass the policy and the CAPTCHA.
        var mismatch = await ProblemAsync(await ChangePasswordRawAsync(first.AccessToken, otp, Pass2, confirm: Pass3));
        Assert.Equal("password.confirmation_mismatch", mismatch.Code);
        var weak = await ProblemAsync(await ChangePasswordRawAsync(first.AccessToken, otp, "qwertyuiop12345"));
        Assert.Equal("password.policy_violation", weak.Code);
        var wrongOld = await ProblemAsync(await ChangePasswordRawAsync(first.AccessToken, "not-the-old-password", Pass2));
        Assert.Equal("password.old_incorrect", wrongOld.Code);

        var changed = await ReadAsync<LoginResponseDto>(await ChangePasswordRawAsync(first.AccessToken, otp, Pass2));
        Assert.False(changed.MustChangePassword);
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/Articles/mine", changed.AccessToken)).StatusCode);

        // The restricted session died with the password change.
        Assert.Equal(HttpStatusCode.Unauthorized, (await GetAsync("/api/Auth/me", first.AccessToken)).StatusCode);

        // The one-time password is gone; the new one works.
        Assert.Equal("auth.invalid_credentials", (await ProblemAsync(await LoginRawAsync(email, otp))).Code);
        Assert.False((await LoginAsync(email, Pass2)).MustChangePassword);
    }

    [DbFact]
    public async Task One_time_password_cannot_be_used_a_second_time()
    {
        var admin = await AdminAsync();
        var name = NewName();
        var email = $"{name}@example.test";
        await PostAsync("/api/Admin/users", new { userName = name, email, role = "Reader" }, admin.AccessToken);
        var otp = OneTimePasswordFrom(Factory.Emails.Last(email)!);

        Assert.True((await LoginAsync(email, otp)).MustChangePassword);   // first use: fine

        var second = await ProblemAsync(await LoginRawAsync(email, otp)); // abandoned the change, tries again
        Assert.Equal(HttpStatusCode.Unauthorized, second.Status);
        Assert.Equal("auth.temporary_password_expired", second.Code);

        // An administrator can issue a fresh one.
        var user = await FindUserAsync(admin.AccessToken, email);
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync($"/api/Admin/users/{user.Id}/reset-password", token: admin.AccessToken)).StatusCode);
        var fresh = OneTimePasswordFrom(Factory.Emails.Last(email)!);
        Assert.NotEqual(otp, fresh);
        Assert.True((await LoginAsync(email, fresh)).MustChangePassword);
    }

    [DbFact]
    public async Task One_time_password_expires_after_its_validity()
    {
        var admin = await AdminAsync();
        var name = NewName();
        var email = $"{name}@example.test";
        await PostAsync("/api/Admin/users", new { userName = name, email, role = "Reader" }, admin.AccessToken);
        var otp = OneTimePasswordFrom(Factory.Emails.Last(email)!);

        await WithDbAsync(async db => await db.Users.Where(u => u.Email == email)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.TemporaryPasswordExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1))));

        var problem = await ProblemAsync(await LoginRawAsync(email, otp));
        Assert.Equal("auth.temporary_password_expired", problem.Code);
    }

    // ------------------------------------------------------------------ history

    [DbFact]
    public async Task Previously_used_passwords_cannot_be_chosen_again()
    {
        var (email, _, _, session) = await NewReaderAsync(Pass1);

        // Same as the current one.
        var same = await ProblemAsync(await ChangePasswordRawAsync(session.AccessToken, Pass1, Pass1));
        Assert.Equal("password.policy_violation", same.Code);
        Assert.Contains(Errors(same, "newPassword"), e => e.Contains("used this password before"));

        var second = await ReadAsync<LoginResponseDto>(await ChangePasswordRawAsync(session.AccessToken, Pass1, Pass2));
        var third = await ReadAsync<LoginResponseDto>(await ChangePasswordRawAsync(second.AccessToken, Pass2, Pass3));

        // Neither of the two older passwords may come back.
        var backToFirst = await ProblemAsync(await ChangePasswordRawAsync(third.AccessToken, Pass3, Pass1));
        Assert.Contains(Errors(backToFirst, "newPassword"), e => e.Contains("used this password before"));
        var backToSecond = await ProblemAsync(await ChangePasswordRawAsync(third.AccessToken, Pass3, Pass2));
        Assert.Contains(Errors(backToSecond, "newPassword"), e => e.Contains("used this password before"));

        var fresh = await ReadAsync<LoginResponseDto>(await ChangePasswordRawAsync(third.AccessToken, Pass3, Pass4));
        Assert.False(string.IsNullOrEmpty(fresh.AccessToken));
        Assert.False(string.IsNullOrEmpty((await LoginAsync(email, Pass4)).AccessToken));
    }

    [DbFact]
    public async Task Password_reset_by_e_mail_applies_the_same_policy_and_history()
    {
        var (email, _, _, _) = await NewReaderAsync(Pass1);

        // The response is the same for unknown accounts.
        Assert.Equal(HttpStatusCode.OK, (await PostAsync("/api/Auth/forgotPassword", new { email = "nobody@example.test", turnstileToken = "ok" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync("/api/Auth/forgotPassword", new { email, turnstileToken = "ok" })).StatusCode);

        var mail = Factory.Emails.Last(email)!;
        var token = Uri.UnescapeDataString(Regex.Match(System.Net.WebUtility.HtmlDecode(mail.Content), @"resetToken=([^&'""]+)").Groups[1].Value);

        object Reset(string password) => new { email, resetCode = token, newPassword = password, confirmNewPassword = password, turnstileToken = "ok" };

        // Old password: refused by the history. Common password: refused by the blocklist.
        Assert.Equal("password.policy_violation", (await ProblemAsync(await PostAsync("/api/Auth/sendResetPassword", Reset(Pass1)))).Code);
        Assert.Equal("password.policy_violation", (await ProblemAsync(await PostAsync("/api/Auth/sendResetPassword", Reset("passwordpassword123")))).Code);
        // Wrong token: generic error.
        var badToken = await ProblemAsync(await PostAsync("/api/Auth/sendResetPassword",
            new { email, resetCode = "forged", newPassword = Pass2, confirmNewPassword = Pass2, turnstileToken = "ok" }));
        Assert.Equal(HttpStatusCode.BadRequest, badToken.Status);

        Assert.Equal(HttpStatusCode.OK, (await PostAsync("/api/Auth/sendResetPassword", Reset(Pass2))).StatusCode);
        Assert.Equal("auth.invalid_credentials", (await ProblemAsync(await LoginRawAsync(email, Pass1))).Code);
        Assert.False(string.IsNullOrEmpty((await LoginAsync(email, Pass2)).AccessToken));

        // A reset token can be used only once.
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync("/api/Auth/sendResetPassword", Reset(Pass3))).StatusCode);
    }

    // ------------------------------------------------------------------ validity (days)

    [DbFact]
    public async Task Expired_password_forces_a_change_and_the_validity_is_an_admin_setting()
    {
        var admin = await AdminAsync();
        var (email, _, _, _) = await NewReaderAsync(Pass1);

        async Task AgePasswordAsync(int days) => await WithDbAsync(async db => await db.Users.Where(u => u.Email == email)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.PasswordChangedAt, DateTimeOffset.UtcNow.AddDays(-days))));

        // Default validity is 90 days: a 100 day old password has expired.
        await AgePasswordAsync(100);
        var expired = await LoginAsync(email, Pass1);
        Assert.True(expired.MustChangePassword);
        Assert.Equal("password_expired", expired.PasswordChangeReason);
        Assert.Equal(HttpStatusCode.Forbidden, (await GetAsync("/api/Articles/mine", expired.AccessToken)).StatusCode);

        // Changing it resets the clock.
        var changed = await ReadAsync<LoginResponseDto>(await ChangePasswordRawAsync(expired.AccessToken, Pass1, Pass2));
        Assert.False(changed.MustChangePassword);
        Assert.False((await LoginAsync(email, Pass2)).MustChangePassword);

        await SetSettingsAsync(admin.AccessToken, validityDays: 30);
        try
        {
            await AgePasswordAsync(40);
            Assert.True((await LoginAsync(email, Pass2)).MustChangePassword);

            await AgePasswordAsync(10);
            Assert.False((await LoginAsync(email, Pass2)).MustChangePassword);

            // 0 = passwords never expire.
            await SetSettingsAsync(admin.AccessToken, validityDays: 0);
            await AgePasswordAsync(1000);
            Assert.False((await LoginAsync(email, Pass2)).MustChangePassword);
        }
        finally
        {
            await SetSettingsAsync(admin.AccessToken, validityDays: 90);
        }
    }
}
