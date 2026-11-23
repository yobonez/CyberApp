using CyberApp.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.Infrastructure;

/// <summary>Switches between the signed-out (login) and signed-in (shell) areas of the app.</summary>
public static class AppNavigation
{
    public static void OpenWorkspace(IServiceProvider services) => SetRoot(services.GetRequiredService<AppShell>());

    public static void OpenLogin(IServiceProvider services) =>
        SetRoot(new NavigationPage(services.GetRequiredService<LoginPage>()));

    private static void SetRoot(Page page)
    {
        var window = Application.Current?.Windows.FirstOrDefault();
        if (window is not null)
            window.Page = page;
    }
}
