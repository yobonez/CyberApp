using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Models;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

/// <summary>Thin, intention-revealing wrapper over ASP.NET Core Identity (password hashing, roles, tokens, TOTP).</summary>
public interface IIdentityService
{
    Task<bool> UserExistByIdAsync(string id);
    Task<bool> UserExistByNameAsync(string username);
    Task<bool> UserExistByEmailAsync(string email);

    Task<ApplicationUser?> FindByEmailAsync(string email);
    Task<ApplicationUser?> FindByIdAsync(string id);
    Task<ApplicationUser?> FindByNameAsync(string userName);

    Task<IList<string>> GetRolesAsync(ApplicationUser user);
    Task<List<UserDto>> GetAllRoleUsersAsync(string roleName);

    Task<bool> CheckPasswordAsync(ApplicationUser user, string password);

    /// <summary>Spends the same time a real password check would, so unknown accounts cannot be told apart by latency.</summary>
    void BurnPasswordCheck(string password);

    /// <summary>
    /// Creates a user. With <paramref name="byAdmin"/> the password policy is bypassed (it is the generated one-time
    /// password), the e-mail is pre-confirmed and the user must change the password at first login.
    /// </summary>
    Task<IdentityOutcome> CreateUserAsync(CreateUserDto dto, string password, string role, bool byAdmin, DateTimeOffset? temporaryPasswordExpiresAt);

    /// <summary>Creates the trap account: policy bypass, no roles, flagged as honeypot.</summary>
    Task<IdentityOutcome> CreateHoneypotUserAsync(string userName, string email, string password);

    Task SaveAsync(ApplicationUser user);

    Task<IdentityOutcome> ChangePasswordAsync(ApplicationUser user, string oldPassword, string newPassword);
    Task<IdentityOutcome> ResetPasswordAsync(ApplicationUser user, string token, string newPassword);
    Task<string> GeneratePasswordResetTokenAsync(ApplicationUser user);
    Task<string> GenerateEmailConfirmationTokenAsync(ApplicationUser user);
    Task<IdentityOutcome> ConfirmEmailAsync(ApplicationUser user, string token);

    /// <summary>Sets an administrator-issued one-time password (policy bypass) and flags the account as "must change password".</summary>
    Task SetTemporaryPasswordAsync(ApplicationUser user, string password, DateTimeOffset expiresAt);

    /// <summary>Stores the user's current password hash in the history and stamps <c>PasswordChangedAt</c>.</summary>
    Task RecordPasswordAsync(ApplicationUser user);

    Task<List<(ApplicationUser User, string Role)>> ListUsersAsync(string? search);
    Task<IdentityOutcome> UpdateUserAsync(ApplicationUser user, string userName, string email);
    Task<IdentityOutcome> SetRoleAsync(ApplicationUser user, string role);
    Task<IdentityOutcome> DeleteUserAsync(ApplicationUser user);
    Task<int> CountActiveAdministratorsAsync();

    Task<AuthenticatorSetup> GetAuthenticatorSetupAsync(ApplicationUser user);
    Task<bool> VerifyTwoFactorCodeAsync(ApplicationUser user, string code);
    Task<bool> RedeemRecoveryCodeAsync(ApplicationUser user, string code);

    /// <summary>Turns 2FA on and returns freshly generated recovery codes.</summary>
    Task<IReadOnlyList<string>> EnableTwoFactorAsync(ApplicationUser user);

    /// <summary>Turns 2FA off and discards the authenticator key.</summary>
    Task DisableTwoFactorAsync(ApplicationUser user);

    Task<int> CountRecoveryCodesAsync(ApplicationUser user);
}
