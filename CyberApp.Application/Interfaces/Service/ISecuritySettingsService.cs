using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface ISecuritySettingsService
{
    Task<SecuritySettingsDto> GetAsync();
    Task<SecuritySettingsDto> UpdateAsync(UpdateSecuritySettingsRequest request, string actor);
}
