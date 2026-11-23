using CyberApp.ApplicationService.Interfaces;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Infrastructure.Auditing;
using CyberApp.Infrastructure.Identity.Services;
using CyberApp.Infrastructure.Persistence;
using CyberApp.Infrastructure.Repository;
using CyberApp.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
namespace CyberApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<ITagRepository, TagRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ISecuritySettingsRepository, SecuritySettingsRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<ILoginAttemptService, LoginAttemptService>();
        services.AddSingleton<IQrCodeService, QrCodeService>();

        // One writer owns the audit file for the whole process.
        services.AddSingleton<IAuditLogStore, CsvAuditLogStore>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
    public static IServiceCollection AddSeeder(this IServiceCollection services)
    {
        services.AddScoped<ISeeder, Seeder>();

        return services;
    }
}
