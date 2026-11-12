namespace CyberApp.ApplicationService.Interfaces.Repository;

public interface IUnitOfWork
{
    void MigrateDbIfItHasPendingMigrations();
    Task SaveChangesAsync();
}
