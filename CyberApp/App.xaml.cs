using CyberApp.Infrastructure;
using CyberApp.Pages;
using CyberApp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;

        // Inactivity timeout / server-side session end: back to the login page, wherever the user is.
        services.GetRequiredService<IAuthenticationService>().SessionEnded += () => AppNavigation.OpenLogin(_services);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new NavigationPage(_services.GetRequiredService<LoginPage>()));
    }
}
