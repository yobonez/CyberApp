using CyberApp.Infrastructure;
using CyberApp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.Pages;

public sealed class SettingsPage : FormPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;

    public SettingsPage(IAuthenticationService authentication, IServiceProvider services) : base("Settings")
    {
        _authentication = authentication;
        _services = services;

        Header("Account", "Settings", $"Signed in as {_authentication.Username ?? "CyberApp user"}.");

        var password = new VerticalStackLayout { Spacing = 10 };
        password.Children.Add(UiTheme.SectionTitle("Password"));
        password.Children.Add(UiTheme.Caption("Changing it signs you out everywhere else."));
        password.Children.Add(UiTheme.Action("Change password", () => Navigation.PushAsync(NewChangePasswordPage()), UiTheme.ButtonKind.Secondary));
        Body.Children.Add(UiTheme.Card(password));

        var twoFactor = new VerticalStackLayout { Spacing = 10 };
        twoFactor.Children.Add(UiTheme.SectionTitle("Two-factor authentication"));
        twoFactor.Children.Add(UiTheme.Caption("Protect your account with a time-based code from an authenticator app (TOTP)."));
        twoFactor.Children.Add(UiTheme.Action("Manage two-factor authentication", () => Navigation.PushAsync(_services.GetRequiredService<TwoFactorSetupPage>()), UiTheme.ButtonKind.Secondary));
        Body.Children.Add(UiTheme.Card(twoFactor));

        Body.Children.Add(UiTheme.Action("Sign out", SignOutAsync, UiTheme.ButtonKind.Danger));
    }

    private ChangePasswordPage NewChangePasswordPage() => _services.GetRequiredService<ChangePasswordPage>();

    private async Task SignOutAsync()
    {
        await _authentication.SignOutAsync();
        AppNavigation.OpenLogin(_services);
    }
}
