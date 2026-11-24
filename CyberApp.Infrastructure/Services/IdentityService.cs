using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Models;
using CyberApp.Domain.Entities;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Infrastructure.Hashers;
using CyberApp.Infrastructure.Persistence;
using CyberApp.Shared.Claims;
using CyberApp.Shared.DTO;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CyberApp.Infrastructure.Identity.Services;

public class IdentityService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext,
    IMemoryCache cache) : IIdentityService
{
    private const string Issuer = "CyberApp";

    private static readonly ApplicationUser DummyUser = new();
    private static readonly Argon2PasswordHasher<ApplicationUser> DummyHasher = new();
    private static readonly Lazy<string> DummyHash = new(() =>
        DummyHasher.HashPassword(DummyUser, "constant-time-placeholder-password"));

    // ------------------------------------------------------------------ sprawdzanie użytkowników

    public async Task<bool> UserExistByIdAsync(string id) => await userManager.FindByIdAsync(id) is not null;
    public async Task<bool> UserExistByNameAsync(string username) => await userManager.FindByNameAsync(username) is not null;
    public async Task<bool> UserExistByEmailAsync(string email) => await userManager.FindByEmailAsync(email) is not null;

    public Task<ApplicationUser?> FindByEmailAsync(string email) => userManager.FindByEmailAsync(email);
    public Task<ApplicationUser?> FindByIdAsync(string id) => userManager.FindByIdAsync(id);
    public Task<ApplicationUser?> FindByNameAsync(string userName) => userManager.FindByNameAsync(userName);

    public Task<IList<string>> GetRolesAsync(ApplicationUser user) => userManager.GetRolesAsync(user);

    public async Task<List<UserDto>> GetAllRoleUsersAsync(string roleName)
    {
        var users = await userManager.GetUsersInRoleAsync(roleName);
        return users
            .Where(u => !u.IsHoneypot)
            .Select(u => new UserDto { Id = u.Id, Email = u.Email, Username = u.UserName })
            .ToList();
    }

    // ------------------------------------------------------------------ hasła

    public Task<bool> CheckPasswordAsync(ApplicationUser user, string password) =>
        userManager.CheckPasswordAsync(user, password);

    public void BurnPasswordCheck(string password) =>
        DummyHasher.VerifyHashedPassword(DummyUser, DummyHash.Value, password);

    public async Task<IdentityOutcome> CreateUserAsync(
        CreateUserDto dto, string password, string role, bool byAdmin, DateTimeOffset? temporaryPasswordExpiresAt)
    {
        var user = new ApplicationUser
        {
            UserName = dto.UserName,
            Email = dto.Email,
            EmailConfirmed = byAdmin,
            MustChangePassword = byAdmin,
            TemporaryPasswordExpiresAt = byAdmin ? temporaryPasswordExpiresAt : null,
            PasswordChangedAt = DateTimeOffset.UtcNow
        };

        IdentityResult result;
        if (byAdmin)
        {
            result = await userManager.CreateAsync(user);
            if (result.Succeeded)
            {
                user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
                result = await userManager.UpdateAsync(user);
            }
        }
        else
        {
            result = await userManager.CreateAsync(user, password);
        }

        if (!result.Succeeded)
            return Map(result);

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return Map(roleResult);
        }

        if (!byAdmin)
            await AddHistoryEntryAsync(user);

        return IdentityOutcome.Success;
    }

    public async Task<IdentityOutcome> CreateHoneypotUserAsync(string userName, string email, string password)
    {
        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            IsHoneypot = true,
            PasswordChangedAt = DateTimeOffset.UtcNow
        };

        var result = await userManager.CreateAsync(user);
        if (!result.Succeeded)
            return Map(result);

        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
        return Map(await userManager.UpdateAsync(user));
    }

    public async Task SaveAsync(ApplicationUser user)
    {
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("Saving the user failed: " + string.Join("; ", result.Errors.Select(e => e.Code)));
    }

    public async Task<IdentityOutcome> ChangePasswordAsync(ApplicationUser user, string oldPassword, string newPassword) =>
        Map(await userManager.ChangePasswordAsync(user, oldPassword, newPassword));

    public async Task<IdentityOutcome> ResetPasswordAsync(ApplicationUser user, string token, string newPassword) =>
        Map(await userManager.ResetPasswordAsync(user, token, newPassword));

    public Task<string> GeneratePasswordResetTokenAsync(ApplicationUser user) =>
        userManager.GeneratePasswordResetTokenAsync(user);

    public Task<string> GenerateEmailConfirmationTokenAsync(ApplicationUser user) =>
        userManager.GenerateEmailConfirmationTokenAsync(user);

    public async Task<IdentityOutcome> ConfirmEmailAsync(ApplicationUser user, string token) =>
        Map(await userManager.ConfirmEmailAsync(user, token));

    public async Task SetTemporaryPasswordAsync(ApplicationUser user, string password, DateTimeOffset expiresAt)
    {
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password);
        user.MustChangePassword = true;
        user.TemporaryPasswordExpiresAt = expiresAt;
        user.TemporaryPasswordUsedAt = null;

        var result = await userManager.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("Could not store the one-time password.");
    }

    public async Task RecordPasswordAsync(ApplicationUser user)
    {
        user.PasswordChangedAt = DateTimeOffset.UtcNow;
        await SaveAsync(user);
        await AddHistoryEntryAsync(user);
    }

    private async Task AddHistoryEntryAsync(ApplicationUser user)
    {
        if (string.IsNullOrEmpty(user.PasswordHash))
            return;

        dbContext.PasswordHistory.Add(new PasswordHistoryEntry
        {
            UserId = user.Id,
            PasswordHash = user.PasswordHash,
            CreatedAt = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync();
    }

    // ------------------------------------------------------------------ administration

    public async Task<List<(ApplicationUser User, string Role)>> ListUsersAsync(string? search)
    {
        var query = userManager.Users.AsNoTracking().Where(u => !u.IsHoneypot);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => u.UserName!.Contains(term) || u.Email!.Contains(term));
        }

        var users = await query.OrderBy(u => u.UserName).Take(500).ToListAsync();
        var ids = users.Select(u => u.Id).ToList();

        var roles = await (from ur in dbContext.UserRoles
                           join r in dbContext.Roles on ur.RoleId equals r.Id
                           where ids.Contains(ur.UserId)
                           select new { ur.UserId, r.Name }).ToListAsync();
        var roleByUser = roles.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.First().Name ?? "");

        return users.Select(u => (u, roleByUser.GetValueOrDefault(u.Id, ""))).ToList();
    }

    public async Task<IdentityOutcome> UpdateUserAsync(ApplicationUser user, string userName, string email)
    {
        var oldName = user.UserName;
        var oldEmail = user.Email;
        var oldConfirmed = user.EmailConfirmed;

        user.UserName = userName;
        user.Email = email;
        user.EmailConfirmed = true;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            user.UserName = oldName;
            user.Email = oldEmail;
            user.EmailConfirmed = oldConfirmed;
        }

        return Map(result);
    }

    public async Task<IdentityOutcome> SetRoleAsync(ApplicationUser user, string role)
    {
        var current = await userManager.GetRolesAsync(user);
        if (current.Count > 0)
        {
            var removed = await userManager.RemoveFromRolesAsync(user, current);
            if (!removed.Succeeded)
                return Map(removed);
        }

        return Map(await userManager.AddToRoleAsync(user, role));
    }

    public async Task<IdentityOutcome> DeleteUserAsync(ApplicationUser user) =>
        Map(await userManager.DeleteAsync(user));

    public async Task<int> CountActiveAdministratorsAsync()
    {
        var admins = await userManager.GetUsersInRoleAsync(RoleNames.Administrator);
        return admins.Count(u => !u.IsBlocked && !u.IsHoneypot);
    }

    // ------------------------------------------------------------------ TOTP

    public async Task<AuthenticatorSetup> GetAuthenticatorSetupAsync(ApplicationUser user)
    {
        // A fresh key for every enrollment attempt; the previous (never confirmed) one is discarded.
        await userManager.ResetAuthenticatorKeyAsync(user);
        var key = await userManager.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException("Could not generate an authenticator key.");

        var label = Uri.EscapeDataString($"{Issuer}:{user.Email}");
        var uri = $"otpauth://totp/{label}?secret={key}&issuer={Uri.EscapeDataString(Issuer)}&digits=6";
        return new AuthenticatorSetup(Group(key), uri);
    }

    public async Task<bool> VerifyTwoFactorCodeAsync(ApplicationUser user, string code)
    {
        if (code.Length != 6 || !code.All(char.IsAsciiDigit))
            return false;

        // TOTP ważny przez 90 sekund
        var usedKey = $"totp-used:{user.Id}:{code}";
        if (cache.TryGetValue(usedKey, out _))
            return false;

        var valid = await userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code);
        if (valid)
            cache.Set(usedKey, true, TimeSpan.FromSeconds(90));
        return valid;
    }

    public async Task<bool> RedeemRecoveryCodeAsync(ApplicationUser user, string code) =>
        (await userManager.RedeemTwoFactorRecoveryCodeAsync(user, code)).Succeeded;

    public async Task<IReadOnlyList<string>> EnableTwoFactorAsync(ApplicationUser user)
    {
        await userManager.SetTwoFactorEnabledAsync(user, true);
        var codes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        return codes?.ToList() ?? [];
    }

    public async Task DisableTwoFactorAsync(ApplicationUser user)
    {
        await userManager.SetTwoFactorEnabledAsync(user, false);
        await userManager.ResetAuthenticatorKeyAsync(user);
        await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 0);
    }

    public Task<int> CountRecoveryCodesAsync(ApplicationUser user) => userManager.CountRecoveryCodesAsync(user);



    // ------------------------------------------------------------------ helpery

    private static IdentityOutcome Map(IdentityResult result) =>
        result.Succeeded
            ? IdentityOutcome.Success
            : new IdentityOutcome(false, result.Errors.Select(e => new IdentityFailure(e.Code, e.Description)).ToList());

    private static string Group(string key)
    {
        var chunks = Enumerable.Range(0, (key.Length + 3) / 4).Select(i => key.Substring(i * 4, Math.Min(4, key.Length - i * 4)));
        return string.Join(' ', chunks);
    }
}