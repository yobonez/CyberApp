using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CyberApp.API.PasswordValidators;

/// <summary>
/// Sprawdznie, czy hasło zostało już użyte. Oczywiście hashowane.
/// </summary>
public sealed class PasswordHistoryValidator(
    ApplicationDbContext db,
    IOptions<PasswordValidationOptions> options) : IPasswordValidator<ApplicationUser>
{
    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(user.Id))
            return IdentityResult.Success;

        var hashes = await db.PasswordHistory.AsNoTracking()
            .Where(p => p.UserId == user.Id)
            .OrderByDescending(p => p.CreatedAt)
            .Take(options.Value.HistoryDepth)
            .Select(p => p.PasswordHash)
            .ToListAsync();

        if (!string.IsNullOrEmpty(user.PasswordHash))
            hashes.Add(user.PasswordHash);

        foreach (var hash in hashes.Distinct())
        {
            if (manager.PasswordHasher.VerifyHashedPassword(user, hash, password) != PasswordVerificationResult.Failed)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "PasswordReused",
                    Description = "You have used this password before. Choose a password you have not used on this account."
                });
            }
        }

        return IdentityResult.Success;
    }
}