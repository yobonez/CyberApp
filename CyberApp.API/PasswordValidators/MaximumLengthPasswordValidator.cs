using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CyberApp.API.PasswordValidators;

/// <summary>Upper bound on password length: long passphrases are welcome (NIST), unbounded input to Argon2 is a DoS vector.</summary>
public sealed class MaximumLengthPasswordValidator(IOptions<PasswordValidationOptions> options) : IPasswordValidator<ApplicationUser>
{
    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        var max = options.Value.MaximumLength;
        return Task.FromResult(password is { } p && p.Length > max
            ? IdentityResult.Failed(new IdentityError { Code = "PasswordTooLong", Description = $"The password must not be longer than {max} characters." })
            : IdentityResult.Success);
    }
}
