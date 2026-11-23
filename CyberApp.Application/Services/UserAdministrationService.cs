using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Helpers;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Shared.Claims;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Errors;
using CyberApp.Shared.Requests;
using Microsoft.Extensions.Options;

namespace CyberApp.ApplicationService.Services;

/// <summary>
/// Administrator operations on accounts. Guard rails: nobody can act on their own account (lock-out / privilege
/// accidents), the fixed ADMIN account is untouchable, and the last administrator can never be removed or demoted.
/// </summary>
public sealed class UserAdministrationService(
    IIdentityService identity,
    IUserService users,
    ISessionService sessions,
    ILoginAttemptService attempts,
    ISecuritySettingsService settings,
    IAuditLogService audit,
    IEmailService email,
    IOptions<OneTimePasswordOptions> oneTimePasswordOptions) : IUserAdministrationService
{
    public async Task<List<AdminUserDto>> ListAsync(string? search)
    {
        var config = await settings.GetAsync();
        var list = await identity.ListUsersAsync(search);
        return list.Select(u => ToDto(u.User, u.Role, config)).ToList();
    }

    public async Task<AdminUserDto> GetAsync(string id)
    {
        var (user, role) = await RequireAsync(id);
        return ToDto(user, role, await settings.GetAsync());
    }

    public async Task<AdminUserDto> CreateAsync(AdminCreateUserRequest request, string callbackUrl)
    {
        if (!RoleNames.IsValid(request.Role))
            throw new ValidationException("role", $"Role must be one of: {string.Join(", ", RoleNames.All)}.");

        await users.CreateAsync(new CreateUserDto
        {
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            CallbackUrl = callbackUrl
        }, "", request.Role, byAdmin: true);

        var created = await identity.FindByEmailAsync(request.Email.Trim())
            ?? throw new InvalidOperationException("The created user could not be loaded.");
        return ToDto(created, request.Role, await settings.GetAsync());
    }

    public async Task<AdminUserDto> UpdateAsync(string id, AdminUpdateUserRequest request, string actorId)
    {
        if (!RoleNames.IsValid(request.Role))
            throw new ValidationException("role", $"Role must be one of: {string.Join(", ", RoleNames.All)}.");

        var (user, currentRole) = await RequireAsync(id);
        var roleChanged = !string.Equals(currentRole, request.Role, StringComparison.Ordinal);

        if (roleChanged)
        {
            if (user.IsSystemAccount)
                throw new OperationNotAllowedException("The fixed ADMIN account cannot change role.");
            if (id == actorId)
                throw new OperationNotAllowedException("You cannot change your own role.");
            if (currentRole == RoleNames.Administrator && await identity.CountActiveAdministratorsAsync() <= 1)
                throw new OperationNotAllowedException("The last administrator cannot be demoted.");
        }

        var oldName = user.UserName;
        var oldEmail = user.Email;
        var newName = request.UserName.Trim();
        var newEmail = request.Email.Trim();

        var changed = !string.Equals(oldName, newName, StringComparison.Ordinal) ||
                      !string.Equals(oldEmail, newEmail, StringComparison.OrdinalIgnoreCase);
        if (changed)
        {
            var outcome = await identity.UpdateUserAsync(user, newName, newEmail);
            if (!outcome.Succeeded)
                throw IdentityErrorMapper.ToValidationException(outcome);
            await audit.LogAsync(AuditActions.UserUpdated, AuditResult.Success,
                $"User '{oldName}' <{oldEmail}> changed to '{newName}' <{newEmail}>.");
        }

        if (roleChanged)
        {
            var outcome = await identity.SetRoleAsync(user, request.Role);
            if (!outcome.Succeeded)
                throw IdentityErrorMapper.ToValidationException(outcome, "role");
            await audit.LogAsync(AuditActions.RoleChanged, AuditResult.Success,
                $"Role of '{newName}' changed from {currentRole} to {request.Role}.");
        }

        if (changed || roleChanged)
            await sessions.RevokeAllForUserAsync(user.Id, "account_updated"); // roles live in the JWT

        return ToDto(user, request.Role, await settings.GetAsync());
    }

    public async Task DeleteAsync(string id, string actorId)
    {
        var (user, role) = await RequireAsync(id);
        EnsureNotSelf(id, actorId, "delete");
        if (user.IsSystemAccount)
            throw new OperationNotAllowedException("The fixed ADMIN account cannot be deleted.");
        if (role == RoleNames.Administrator && !user.IsBlocked && await identity.CountActiveAdministratorsAsync() <= 1)
            throw new OperationNotAllowedException("The last administrator cannot be deleted.");

        await sessions.RevokeAllForUserAsync(user.Id, "account_deleted");
        var name = user.UserName;
        var outcome = await identity.DeleteUserAsync(user);
        if (!outcome.Succeeded)
            throw new BadRequestException(outcome.Describe());

        await audit.LogAsync(AuditActions.UserDeleted, AuditResult.Success, $"User '{name}' ({role}) deleted.");
    }

    public async Task BlockAsync(string id, string actorId)
    {
        var (user, role) = await RequireAsync(id);
        EnsureNotSelf(id, actorId, "block");
        if (user.IsSystemAccount)
            throw new OperationNotAllowedException("The fixed ADMIN account cannot be blocked.");
        if (role == RoleNames.Administrator && !user.IsBlocked && await identity.CountActiveAdministratorsAsync() <= 1)
            throw new OperationNotAllowedException("The last administrator cannot be blocked.");

        user.IsBlocked = true;
        user.BlockedAt = DateTimeOffset.UtcNow;
        await identity.SaveAsync(user);
        await sessions.RevokeAllForUserAsync(user.Id, "account_blocked");

        await audit.LogAsync(AuditActions.UserBlocked, AuditResult.Success, $"User '{user.UserName}' blocked by an administrator.");
    }

    public async Task UnblockAsync(string id, string actorId)
    {
        var (user, _) = await RequireAsync(id);

        user.IsBlocked = false;
        user.BlockedAt = null;
        await identity.SaveAsync(user);
        await attempts.UnlockAsync(user);

        await audit.LogAsync(AuditActions.UserUnblocked, AuditResult.Success,
            $"User '{user.UserName}' unblocked (failed-login counter cleared).");
    }

    public async Task ResetPasswordAsync(string id, string actorId)
    {
        var (user, _) = await RequireAsync(id);
        EnsureNotSelf(id, actorId, "reset the password of");

        var validity = oneTimePasswordOptions.Value.ValidityHours;
        var password = OneTimePasswordGenerator.GenerateFourWordPassphrase();
        await identity.SetTemporaryPasswordAsync(user, password, DateTimeOffset.UtcNow.AddHours(validity));
        await attempts.UnlockAsync(user);
        await sessions.RevokeAllForUserAsync(user.Id, "password_reset_by_admin");

        AccountEmails.SendTemporaryPassword(email, user.Email!, user.UserName!, password, validity);
        await audit.LogAsync(AuditActions.OneTimePasswordIssued, AuditResult.Success,
            $"One-time password issued to '{user.UserName}' by an administrator (valid {validity} h).");
    }

    public async Task ResetTwoFactorAsync(string id, string actorId)
    {
        var (user, _) = await RequireAsync(id);

        await identity.DisableTwoFactorAsync(user);
        await sessions.RevokeAllForUserAsync(user.Id, "two_factor_reset");
        await audit.LogAsync(AuditActions.TwoFactorReset, AuditResult.Success,
            $"Two-factor authentication of '{user.UserName}' reset by an administrator.");
    }

    private async Task<(ApplicationUser User, string Role)> RequireAsync(string id)
    {
        var user = await identity.FindByIdAsync(id);
        if (user is null || user.IsHoneypot)
            throw new NotFoundException("User not found.");

        var roles = await identity.GetRolesAsync(user);
        return (user, roles.FirstOrDefault() ?? "");
    }

    private static void EnsureNotSelf(string id, string actorId, string verb)
    {
        if (id == actorId)
            throw new OperationNotAllowedException($"You cannot {verb} your own account.");
    }

    private static AdminUserDto ToDto(ApplicationUser user, string role, SecuritySettingsDto config)
    {
        var expires = config.PasswordValidityDays > 0 && user.PasswordChangedAt is { } changed
            ? changed.AddDays(config.PasswordValidityDays)
            : (DateTimeOffset?)null;

        return new AdminUserDto
        {
            Id = user.Id,
            UserName = user.UserName ?? "",
            Email = user.Email ?? "",
            Role = role,
            IsBlocked = user.IsBlocked,
            IsLockedOut = user.LockoutEnd is { } end && end > DateTimeOffset.UtcNow,
            LockoutEnd = user.LockoutEnd,
            TwoFactorEnabled = user.TwoFactorEnabled,
            MustChangePassword = user.MustChangePassword,
            PasswordChangedAt = user.PasswordChangedAt,
            PasswordExpiresAt = expires,
            IsSystemAccount = user.IsSystemAccount
        };
    }
}
