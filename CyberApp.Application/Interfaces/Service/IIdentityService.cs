using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Models;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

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

    void BurnPasswordCheck(string password);

    Task<IdentityOutcome> CreateUserAsync(CreateUserDto dto, string password, string role, bool byAdmin, DateTimeOffset? temporaryPasswordExpiresAt);

    Task<IdentityOutcome> CreateHoneypotUserAsync(string userName, string email, string password);

    Task SaveAsync(ApplicationUser user);

    Task<IdentityOutcome> ChangePasswordAsync(ApplicationUser user, string oldPassword, string newPassword);
    Task<IdentityOutcome> ResetPasswordAsync(ApplicationUser user, string token, string newPassword);
    Task<string> GeneratePasswordResetTokenAsync(ApplicationUser user);
    Task<string> GenerateEmailConfirmationTokenAsync(ApplicationUser user);
    Task<IdentityOutcome> ConfirmEmailAsync(ApplicationUser user, string token);

    Task SetTemporaryPasswordAsync(ApplicationUser user, string password, DateTimeOffset expiresAt);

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