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
        services.AddOptions<TurnstileOptions>()
            .BindConfiguration(TurnstileOptions.Turnstile)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddSmtpOptions(this IServiceCollection services)
    {
        services.AddOptions<SmtpOptions>()
            .BindConfiguration(SmtpOptions.Smtp)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IClientAuditContext, ClientAuditContext>();
        services.AddMemoryCache();

        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<ISecuritySettingsService, SecuritySettingsService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IHoneytokenService, HoneytokenService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<IEmailService, EmailService>();

        services.AddScoped<IArticleService, ArticleService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ICategoryService, CategoryService>();

        return services;
    }

    public static IServiceCollection AddSecurityOptions(this IServiceCollection services)
    {
        services.AddOptions<LoginProtectionOptions>()
            .BindConfiguration(LoginProtectionOptions.LoginProtection)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<OneTimePasswordOptions>()
            .BindConfiguration(OneTimePasswordOptions.OneTimePassword)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<SessionOptions>()
            .BindConfiguration(SessionOptions.Session)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AuditLogOptions>()
            .BindConfiguration(AuditLogOptions.AuditLog)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AlertOptions>()
            .BindConfiguration(AlertOptions.Alerts)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DiscordWebhookOptions>()
            .BindConfiguration(DiscordWebhookOptions.Discord)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<HoneytokenOptions>()
            .BindConfiguration(HoneytokenOptions.Honeytokens)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ClientIpOptions>()
            .BindConfiguration(ClientIpOptions.ClientIp)
            .ValidateOnStart();

        services.AddOptions<PublicUrlOptions>()
            .BindConfiguration(PublicUrlOptions.PublicUrl)
            .Validate(o => string.IsNullOrWhiteSpace(o.BaseUrl) ||
                           (Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"),
                "PublicUrl:BaseUrl must be an absolute http(s) URL.")
            .ValidateOnStart();

        return services;
    }

}
