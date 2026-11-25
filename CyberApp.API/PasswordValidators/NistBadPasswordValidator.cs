using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CyberApp.API.PasswordValidators;

/// <summary>
/// Odrzucanie złych haseł, które zawierają danych logowania użytkownika i niepożądane właściwości
/// </summary>
public sealed class NistBadPasswordValidator(IOptions<PasswordValidationOptions> options) : IPasswordValidator<ApplicationUser>
{
    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        if (string.IsNullOrEmpty(password))
            return Task.FromResult(IdentityResult.Success);

        if (BadPasswordList.IsBad(password))
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordCommon",
                Description = "This password is too common or appears in lists of leaked passwords. Choose a longer, less predictable passphrase."
            }));
        }

        if (ContainsContextWord(password, user, options.Value.ContextWords))
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordContainsContext",
                Description = "The password must not contain your user name, the name part of your e-mail address or the name of the service."
            }));
        }

        return Task.FromResult(IdentityResult.Success);
    }

    public static bool ContainsContextWord(string password, ApplicationUser user, IEnumerable<string> contextWords)
    {
        var lower = password.ToLowerInvariant();
        var compact = new string(lower.Where(char.IsLetterOrDigit).ToArray());

        var words = new List<string>(contextWords);
        if (!string.IsNullOrWhiteSpace(user.UserName))
            words.Add(user.UserName);
        if (!string.IsNullOrWhiteSpace(user.Email))
            words.Add(user.Email.Split('@')[0]);

        foreach (var word in words)
        {
            var w = word.Trim().ToLowerInvariant();
            if (w.Length < 3)
                continue;

            var wCompact = new string(w.Where(char.IsLetterOrDigit).ToArray());
            if (lower.Contains(w, StringComparison.Ordinal) ||
                (wCompact.Length >= 3 && compact.Contains(wCompact, StringComparison.Ordinal)))
                return true;
        }

        return false;
    }
}