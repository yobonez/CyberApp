using CyberApp.ApplicationService.Options;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.ApplicationService;

public static class DependencyInjection
{
    public static IServiceCollection AddTurnstileConfiguration(this IServiceCollection services)
    {
        services.AddOptions<ConnectionOptions>()
            .BindConfiguration("")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        //services.AddOptions<TurnstileOptions>()
        //    .BindConfiguration("")
        //    .ValidateDataAnnotations()
        //    .ValidateOnStart();

        return services;
    }

}
