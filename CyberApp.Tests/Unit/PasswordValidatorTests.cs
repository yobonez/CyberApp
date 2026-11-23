using CyberApp.API.PasswordValidators;
using CyberApp.ApplicationService.Helpers;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CyberApp.Tests.Unit;

public class PasswordValidatorTests
{
    private sealed class FixedSettings(bool sequenceValidatorEnabled) : ISecuritySettingsService
    {
        public Task<SecuritySettingsDto> GetAsync() => Task.FromResult(new SecuritySettingsDto
        {
            SequenceValidatorEnabled = sequenceValidatorEnabled,
            PasswordValidityDays = 90,
            InactivityTimeoutMinutes = 15,
            MaxFailedLoginAttempts = 5
        });

        public Task<SecuritySettingsDto> UpdateAsync(UpdateSecuritySettingsRequest request, string actor) => throw new NotSupportedException();
    }

    private static readonly ApplicationUser User = new() { UserName = "jan.kowalski", Email = "jan.kowalski@example.test" };

    private static Task<IdentityResult> Run(IPasswordValidator<ApplicationUser> validator, string password) =>
        validator.ValidateAsync(null!, User, password);

    // ------------------------------------------------------------------ variant 3: keyboard sequences + ascending runs

    [Theory]
    [InlineData("tulips-qwerty-in-the-garden")]   // keyboard row
    [InlineData("tulips-asdf-in-the-garden")]     // keyboard row
    [InlineData("tulips-1234-in-the-garden")]     // ascending digits
    [InlineData("tulips-abcd-in-the-garden")]     // ascending letters
    [InlineData("tulips-dcba-in-the-garden")]     // descending letters
    [InlineData("tulips-aaaa-in-the-garden")]     // repeated characters
    [InlineData("tulips-QWERTY-in-the-garden")]   // case-insensitive
    public async Task Sequence_validator_rejects_sequences_when_enabled(string password)
    {
        var result = await Run(new AdvancedSequencePasswordValidator(new FixedSettings(true)), password);
        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Code == "PasswordWeakSequence");
    }

    [Theory]
    [InlineData("tulips-abcd-in-the-garden")]
    [InlineData("tulips-1234-in-the-garden")]
    [InlineData("tulips-qwerty-in-the-garden")]
    public async Task Sequence_validator_is_inactive_when_the_admin_switches_it_off(string password)
    {
        var result = await Run(new AdvancedSequencePasswordValidator(new FixedSettings(false)), password);
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("granite-lantern-harvest-meadow")]
    [InlineData("tulips-abc-in-the-garden")]   // 3 in a row is still allowed
    [InlineData("velvet-harbour-quartz-seventeen")]
    public async Task Sequence_validator_accepts_ordinary_passphrases(string password)
    {
        var result = await Run(new AdvancedSequencePasswordValidator(new FixedSettings(true)), password);
        Assert.True(result.Succeeded, string.Join(";", result.Errors.Select(e => e.Description)));
    }

    // ------------------------------------------------------------------ NIST bad-password list

    private static NistBadPasswordValidator Nist() => new(Options.Create(new PasswordValidationOptions()));

    [Fact]
    public void Blocklist_is_loaded_from_the_embedded_resource()
    {
        Assert.True(BadPasswordList.Count > 10_000);
        Assert.True(BadPasswordList.Contains("password"));
    }

    [Theory]
    [InlineData("password")]
    [InlineData("P@ssw0rd")]                 // leetspeak + case
    [InlineData("passwordpassword")]         // listed password repeated (15+ chars)
    [InlineData("iloveyouiloveyou")]
    [InlineData("Password123456789")]        // listed password decorated with digits
    [InlineData("1234567890123456")]
    [InlineData("Qwerty!Qwerty!Qwerty!")]
    public async Task Nist_validator_rejects_common_passwords_and_their_disguises(string password)
    {
        var result = await Run(Nist(), password);
        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Code == "PasswordCommon");
    }

    [Theory]
    [InlineData("granite-lantern-harvest-meadow")]
    [InlineData("velvet-harbour-quartz-seventeen")]
    [InlineData("correct-battery-horse-wizard-9")]
    public async Task Nist_validator_accepts_unpredictable_passphrases(string password)
    {
        var result = await Run(Nist(), password);
        Assert.True(result.Succeeded, string.Join(";", result.Errors.Select(e => e.Description)));
    }

    [Theory]
    [InlineData("my-jan.kowalski-secret-phrase")]   // user name
    [InlineData("my-janKowalski-secret-phrase")]    // user name without separator
    [InlineData("jan.kowalski-granite-lantern")]
    [InlineData("granite-CyberApp-lantern-meadow")] // service name
    public async Task Nist_validator_rejects_context_specific_words(string password)
    {
        var result = await Run(Nist(), password);
        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Code == "PasswordContainsContext");
    }

    [Fact]
    public async Task Maximum_length_is_enforced()
    {
        var validator = new MaximumLengthPasswordValidator(Options.Create(new PasswordValidationOptions { MaximumLength = 128 }));
        Assert.True((await Run(validator, new string('x', 128))).Succeeded);
        Assert.False((await Run(validator, new string('x', 129))).Succeeded);
    }

    // ------------------------------------------------------------------ variant 3 one-time password

    [Fact]
    public void One_time_password_is_four_words_joined_by_dashes()
    {
        for (var i = 0; i < 200; i++)
        {
            var password = OneTimePasswordGenerator.GenerateFourWordPassphrase();
            var words = password.Split('-');
            Assert.Equal(4, words.Length);
            Assert.All(words, w => Assert.Matches(@"^\p{L}+$", w));
        }
    }

    [Fact]
    public void One_time_password_is_random()
    {
        var set = Enumerable.Range(0, 50).Select(_ => OneTimePasswordGenerator.GenerateFourWordPassphrase()).ToHashSet();
        Assert.True(set.Count > 25);
    }
}
