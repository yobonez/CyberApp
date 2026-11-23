using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.Domain.Entities;
using CyberApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Infrastructure.Repository;

internal class AlertRepository(ApplicationDbContext dbContext)
    : Repository<SecurityAlert>(dbContext), IAlertRepository
{
    public async Task<List<SecurityAlert>> GetRecentAsync(bool onlyUnacknowledged, int take)
    {
        var query = _dbSet.AsNoTracking().AsQueryable();
        if (onlyUnacknowledged)
            query = query.Where(a => !a.IsAcknowledged);

        return await query.OrderByDescending(a => a.CreatedAt).Take(take).ToListAsync();
    }
}
