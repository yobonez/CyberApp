using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Repository;

public interface IAlertRepository : IRepository<SecurityAlert>
{
    Task<List<SecurityAlert>> GetRecentAsync(bool onlyUnacknowledged, int take);
}
