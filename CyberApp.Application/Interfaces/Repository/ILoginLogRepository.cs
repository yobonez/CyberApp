using CyberApp.ApplicationService.Interfaces.Repositories;
using CyberApp.Domain;

namespace CyberApp.ApplicationService.Interfaces.Repository;

public interface ILoginLogRepository : IRepository<Login>
{
    Task<List<Login>?> GetLoginAttempts(string kodOdb, int fromIndex, int amount);
}
