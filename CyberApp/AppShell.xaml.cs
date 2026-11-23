using CyberApp.Pages;
using CyberApp.Services;

namespace CyberApp;

public sealed partial class AppShell : Shell
{
    private static bool _routesRegistered;

    public AppShell(IServiceProvider services, IAuthenticationService authentication)
    {
        InitializeComponent();
        Title = "CyberApp";
        FlyoutBehavior = FlyoutBehavior.Disabled;
        Shell.SetNavBarIsVisible(this, true);

        var tabs = new TabBar();
        AddTab(tabs, services, "Articles", "articles", typeof(ArticleFeedPage));

        if (authentication.HasRole("Redactor") || authentication.HasRole("Administrator"))
            AddTab(tabs, services, "My articles", "my-articles", typeof(MyArticlesPage));

        if (authentication.HasRole("Administrator"))
        {
            AddTab(tabs, services, "Users", "admin-users", typeof(AdminPage));
            AddTab(tabs, services, "Security", "admin-security", typeof(AdminSecurityPage));
            AddTab(tabs, services, "Logs", "admin-logs", typeof(AdminLogsPage));
        }

        AddTab(tabs, services, "Settings", "settings", typeof(SettingsPage));
        Items.Add(tabs);

        // Moving around the app counts as activity for the inactivity timer.
        Navigated += (_, _) => authentication.NotifyActivity();

        if (!_routesRegistered)
        {
            Routing.RegisterRoute(nameof(ArticleDetailPage), typeof(ArticleDetailPage));
            Routing.RegisterRoute(nameof(ArticleEditorPage), typeof(ArticleEditorPage));
            _routesRegistered = true;
        }
    }

    private static void AddTab(TabBar tabs, IServiceProvider services, string title, string route, Type pageType)
    {
        var tab = new Tab { Title = title, Route = route };
        tab.Items.Add(new ShellContent
        {
            Title = title,
            Route = route + "-content",
            ContentTemplate = new DataTemplate(() => (Page)services.GetRequiredService(pageType))
        });
        tabs.Items.Add(tab);
    }
}
