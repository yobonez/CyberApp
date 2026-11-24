using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Repository;

public interface ISecuritySettingsRepository : IRepository<SecuritySettings>
{
    Task<SecuritySettings?> GetAsync();
}