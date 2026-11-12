namespace CyberApp.Application.Interfaces.Repository;

public interface IUnitOfWork
{
    void MigrateDbIfItHasPendingMigrations();
    Task SaveChangesAsync();
}
