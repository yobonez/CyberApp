using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CyberApp.API.PasswordValidators;

// walidator długości hasła. Długie hasła są ok, ale za duże mogą się stać wektorem ataku DoS z powodu działania Argon2id.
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