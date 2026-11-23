using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.Domain.Entities;
using CyberApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Infrastructure.Repository;

internal class SecuritySettingsRepository(ApplicationDbContext dbContext)
    : Repository<SecuritySettings>(dbContext), ISecuritySettingsRepository
{
    public async Task<SecuritySettings?> GetAsync() =>
        await _dbSet.FirstOrDefaultAsync(s => s.Id == SecuritySettings.SingletonId);
}
