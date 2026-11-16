using CyberApp.ApplicationService.Interfaces;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Infrastructure.Identity.Services;
using CyberApp.Infrastructure.Persistence;
using CyberApp.Infrastructure.Repository;
using Microsoft.Extensions.DependencyInjection;
namespace CyberApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ILoginLogRepository, LoginLogRepository>();

        services.AddScoped<IIdentityService, IdentityService>();


        return services;
    }
    public static IServiceCollection AddSeeder(this IServiceCollection services)
    {
        services.AddScoped<ISeeder, Seeder>();

        return services;
    }
}
