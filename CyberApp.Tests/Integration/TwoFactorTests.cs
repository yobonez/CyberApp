using System.Net;
using CyberApp.Shared.DTO;
using CyberApp.Tests.Support;

namespace CyberApp.Tests.Integration;

/// <summary>Exercise 1, bonus: TOTP two-factor authentication.</summary>
[Collection("api")]
public class TwoFactorTests(MainFixture fx) : ApiTestBase(fx.Factory)
{
    private async Task<(string Email, string Id, LoginResponseDto Session, string Key, List<string> Recovery)> EnrolledUserAsync()
    {
        var (email, _, id, session) = await NewReaderAsync();

        var setup = await ReadAsync<TwoFactorSetupDto>(await PostAsync("/api/Auth/2fa/setup", token: session.AccessToken));
        Assert.StartsWith("otpauth://totp/", setup.AuthenticatorUri);
        Assert.False(string.IsNullOrEmpty(setup.QrCodePngBase64));
        var png = Convert.FromBase64String(setup.QrCodePngBase64);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png.Take(4));   // it really is a PNG

        // Wrong code: not enabled.
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("/api/Auth/2fa/enable", new { code = "000000" }, session.AccessToken)).StatusCode);

        var codes = await ReadAsync<RecoveryCodesDto>(
            await PostAsync("/api/Auth/2fa/enable", new { code = TotpCode(setup.SharedKey) }, session.AccessToken));
        Assert.Equal(10, codes.RecoveryCodes.Count);

        var status = await ReadAsync<TwoFactorStatusDto>(await GetAsync("/api/Auth/2fa/status", session.AccessToken));
        Assert.True(status.Enabled);
        Assert.Equal(10, status.RecoveryCodesLeft);
        return (email, id, session, setup.SharedKey, codes.RecoveryCodes);
    }

    [DbFact]
    public async Task Login_requires_the_totp_code_once_two_factor_is_enabled()
    {
        var (email, _, _, key, _) = await EnrolledUserAsync();

        var step1 = await LoginAsync(email, Pass1);
        Assert.True(step1.RequiresTwoFactor);
        Assert.Equal("", step1.AccessToken);        // no session yet
        Assert.False(string.IsNullOrEmpty(step1.TwoFactorToken));

        var wrong = await ProblemAsync(await PostAsync("/api/Auth/login/2fa", new { twoFactorToken = step1.TwoFactorToken, code = "123456" }));
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.Status);
        Assert.Equal("auth.two_factor_invalid", wrong.Code);

        var step2 = await ReadAsync<LoginResponseDto>(await PostAsync("/api/Auth/login/2fa",
            new { twoFactorToken = step1.TwoFactorToken, code = TotpCode(key, DateTimeOffset.UtcNow.AddSeconds(30)) }));
        Assert.False(string.IsNullOrEmpty(step2.AccessToken));
        Assert.Equal(HttpStatusCode.OK, (await GetAsync("/api/Auth/me", step2.AccessToken)).StatusCode);

        // The ticket is single use, and a code that was just used cannot be replayed.
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostAsync("/api/Auth/login/2fa",
            new { twoFactorToken = step1.TwoFactorToken, code = TotpCode(key, DateTimeOffset.UtcNow.AddSeconds(30)) })).StatusCode);

        var again = await LoginAsync(email, Pass1);
        var replay = await ProblemAsync(await PostAsync("/api/Auth/login/2fa",
            new { twoFactorToken = again.TwoFactorToken, code = TotpCode(key, DateTimeOffset.UtcNow.AddSeconds(30)) }));
        Assert.Equal("auth.two_factor_invalid", replay.Code);
    }

    [DbFact]
    public async Task A_recovery_code_works_exactly_once()
    {
        var (email, _, _, _, recovery) = await EnrolledUserAsync();

        var step1 = await LoginAsync(email, Pass1);
        var ok = await ReadAsync<LoginResponseDto>(await PostAsync("/api/Auth/login/2fa", new { twoFactorToken = step1.TwoFactorToken, code = recovery[0] }));
        Assert.False(string.IsNullOrEmpty(ok.AccessToken));

        var step1b = await LoginAsync(email, Pass1);
        var reused = await ProblemAsync(await PostAsync("/api/Auth/login/2fa", new { twoFactorToken = step1b.TwoFactorToken, code = recovery[0] }));
        Assert.Equal("auth.two_factor_invalid", reused.Code);
    }

    [DbFact]
    public async Task Wrong_totp_codes_count_towards_the_lockout()
    {
        var (email, _, _, _, _) = await EnrolledUserAsync();

        var step1 = await LoginAsync(email, Pass1);
        for (var i = 0; i < 4; i++)
            Assert.Equal("auth.two_factor_invalid", (await ProblemAsync(await PostAsync("/api/Auth/login/2fa",
                new { twoFactorToken = step1.TwoFactorToken, code = "00000" + i }))).Code);

        var locked = await ProblemAsync(await PostAsync("/api/Auth/login/2fa", new { twoFactorToken = step1.TwoFactorToken, code = "000009" }));
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.Status);
        Assert.Equal("auth.locked", locked.Code);
    }

    [DbFact]
    public async Task User_can_disable_two_factor_with_password_and_code()
    {
        var (email, _, session, key, _) = await EnrolledUserAsync();

        var denied = await PostAsync("/api/Auth/2fa/disable", new { password = "wrong-password-here", code = TotpCode(key, DateTimeOffset.UtcNow.AddSeconds(60)) }, session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);

        var ok = await PostAsync("/api/Auth/2fa/disable", new { password = Pass1, code = TotpCode(key, DateTimeOffset.UtcNow.AddSeconds(60)) }, session.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);

        Assert.False((await LoginAsync(email, Pass1)).RequiresTwoFactor);
    }

    [DbFact]
    public async Task Administrator_can_reset_the_second_factor_of_a_user_who_lost_the_device()
    {
        var (email, id, _, _, _) = await EnrolledUserAsync();
        var admin = await AdminAsync();

        Assert.True((await LoginAsync(email, Pass1)).RequiresTwoFactor);
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync($"/api/Admin/users/{id}/reset-two-factor", token: admin.AccessToken)).StatusCode);

        var after = await LoginAsync(email, Pass1);
        Assert.False(after.RequiresTwoFactor);
        Assert.False(string.IsNullOrEmpty(after.AccessToken));
    }
}
