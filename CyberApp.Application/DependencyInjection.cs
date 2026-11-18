using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.ApplicationService.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.ApplicationService;

public static class DependencyInjection
{
    public static IServiceCollection AddDBConnectionOptions(this IServiceCollection services)
    {   
        services.AddOptions<ConnectionOptions>()
            .BindConfiguration(ConnectionOptions.Connection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddTurnstileConfiguration(this IServiceCollection services)
    {
        //services.AddOptions<TurnstileOptions>()
        //    .BindConfiguration(TurnstileOptions.Turnstile)
        //    .ValidateDataAnnotations()
        //    .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IClientAuditContext, ClientAuditContext>();
        services.AddMemoryCache();
        services.AddScoped<ITokenRevocationService, TokenRevocationService>();
        services.AddScoped<ILoginLogService, LoginLogService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IEmailService, EmailService>();

        services.AddScoped<IArticleService, ArticleService>();
        services.AddScoped<ICommentService, CommentService>();

        return services;
        //services.AddScoped<ITurnstileService, TurnstileService>();
    }

}
