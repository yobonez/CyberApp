using Microsoft.EntityFrameworkCore;
using CyberApp.Infrastructure.Persistence;
using CyberApp.ApplicationService.Interfaces.Repository;

namespace CyberApp.Infrastructure.Repository
{
    public class UnitOfWork(ApplicationDbContext dbContext) : IUnitOfWork
    {
        public void MigrateDbIfItHasPendingMigrations()
        {
            dbContext.Database.Migrate();
        }

        public async Task SaveChangesAsync() =>
            await dbContext.SaveChangesAsync();
    }
}