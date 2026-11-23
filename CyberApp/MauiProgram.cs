using CyberApp.APIClient;
using CyberApp.APIClient.Clients;
using CyberApp.Controls;
using CyberApp.Infrastructure;
using CyberApp.Pages;
using CyberApp.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CyberApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();

#if ANDROID
        // Cloudflare Turnstile needs JavaScript, DOM storage and third-party
        // cookies in the Android WebView used by TurnstileChallengeView.
        Microsoft.Maui.Handlers.WebViewHandler.Mapper.AppendToMapping(
            "TurnstileWebViewSettings",
            (handler, _) =>
            {
                handler.PlatformView.Settings.JavaScriptEnabled = true;
                handler.PlatformView.Settings.DomStorageEnabled = true;
                handler.PlatformView.Settings.LoadWithOverviewMode = true;
                handler.PlatformView.Settings.UseWideViewPort = true;
                Android.Webkit.CookieManager.Instance.SetAcceptCookie(true);
                Android.Webkit.CookieManager.Instance.SetAcceptThirdPartyCookies(handler.PlatformView, true);
            });
#endif

        AddApiClient<AuthControllerClient>(builder.Services);
        AddApiClient<ArticlesControllerClient>(builder.Services);
        AddApiClient<CommentsControllerClient>(builder.Services);
        AddApiClient<AdminControllerClient>(builder.Services);
        AddApiClient<StaticControllerClient>(builder.Services);
        AddApiClient<CategoriesControllerClient>(builder.Services);

        builder.Services.AddSingleton<IAuthenticationService, AuthenticationService>();
        builder.Services.AddTransient<TurnstileChallengeView>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddTransient<ForgotPasswordPage>();
        builder.Services.AddTransient<VerifyEmailPage>();
        builder.Services.AddTransient<ResetPasswordPage>();
        builder.Services.AddTransient<ArticleFeedPage>();
        builder.Services.AddTransient<ArticleDetailPage>();
        builder.Services.AddTransient<MyArticlesPage>();
        builder.Services.AddTransient<ArticleEditorPage>();
        builder.Services.AddTransient<AdminPage>();
        builder.Services.AddTransient<AdminSecurityPage>();
        builder.Services.AddTransient<AdminLogsPage>();
        builder.Services.AddTransient<TwoFactorPage>();
        builder.Services.AddTransient<TwoFactorSetupPage>();
        builder.Services.AddTransient<ChangePasswordPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static void AddApiClient<TClient>(IServiceCollection services) where TClient : class
    {
        var client = services.AddHttpClient<TClient>(ConfigureApiClient);
#if DEBUG
        // The local ASP.NET Core development certificate is not trusted by the
        // Android emulator. This bypass is compiled only into Debug builds.
        client.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        });
#endif
    }

    private static void ConfigureApiClient(IServiceProvider _, HttpClient client)
    {
        client.BaseAddress = new Uri(ApiSettings.BaseAddress, UriKind.Absolute);
        client.Timeout = TimeSpan.FromSeconds(30);
    }
}
