using Microsoft.EntityFrameworkCore;
using CyberApp.Infrastructure.Persistence;
using CyberApp.Application.Interfaces.Repository;

namespace CyberApp.Infrastructure.Repository
{
    public class UnitOfWork(ApplicationDbContext dbContext) : IUnitOfWork
    {
        public void MigrateDbIfItHasPendingMigrations()
        {
            if (dbContext.Database.GetPendingMigrations().Any())
                dbContext.Database.Migrate();
        }

        public async Task SaveChangesAsync() =>
            await dbContext.SaveChangesAsync();
    }
}