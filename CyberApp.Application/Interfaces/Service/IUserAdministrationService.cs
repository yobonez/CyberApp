using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Interfaces.Service;

/// <summary>Administrator operations on user accounts (list, create, edit, block, remove, reset).</summary>
public interface IUserAdministrationService
{
    Task<List<AdminUserDto>> ListAsync(string? search);
    Task<AdminUserDto> GetAsync(string id);
    Task<AdminUserDto> CreateAsync(AdminCreateUserRequest request, string callbackUrl);
    Task<AdminUserDto> UpdateAsync(string id, AdminUpdateUserRequest request, string actorId);
    Task DeleteAsync(string id, string actorId);
    Task BlockAsync(string id, string actorId);
    Task UnblockAsync(string id, string actorId);
    Task ResetPasswordAsync(string id, string actorId);
    Task ResetTwoFactorAsync(string id, string actorId);
}
