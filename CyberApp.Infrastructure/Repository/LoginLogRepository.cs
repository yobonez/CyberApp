using CyberApp.Infrastructure.Persistence;
using CyberApp.Domain;
using Microsoft.EntityFrameworkCore;
using Techniak.Infrastructure.Repository;
using CyberApp.ApplicationService.Interfaces.Repository;

namespace CyberApp.Infrastructure.Repository;

internal class LoginLogRepository(ApplicationDbContext dbContext) : Repository<Login>(dbContext), ILoginLogRepository
{
    public async Task<List<Login>?> GetLoginAttempts(string kodOdb, int fromIndex, int amount)
    {
        var lastLoginAttempts =
            await _dbSet
                .Where(l => l.Username == kodOdb)
                .OrderByDescending(l => l.Date)
                .ThenByDescending(l => l.Hour)
                .Skip(fromIndex)
                .Take(amount)
                .ToListAsync();

        return lastLoginAttempts;
    }
}