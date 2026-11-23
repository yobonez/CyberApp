using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Repository;

public interface ISecuritySettingsRepository : IRepository<SecuritySettings>
{
    /// <summary>Returns the singleton settings row, or null if it was not created yet.</summary>
    Task<SecuritySettings?> GetAsync();
}
