using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.Pages;

public sealed class SettingsPage : ContentPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly Entry _oldPassword = UiTheme.Entry("Current password", password: true);
    private readonly Entry _newPassword = UiTheme.Entry("New password", password: true);
    private readonly Label _status = UiTheme.StatusLabel();

    public SettingsPage(IAuthenticationService authentication, IServiceProvider services)
    {
        _authentication = authentication;
        _services = services;

        var change = new Button { Text = "Change password", BackgroundColor = UiTheme.Primary, TextColor = UiTheme.Background, CornerRadius = 12 };
        change.Clicked += ChangePasswordClicked;
        var logout = new Button { Text = "Sign out", BackgroundColor = UiTheme.SurfaceAlt, TextColor = UiTheme.Danger, CornerRadius = 12 };
        logout.Clicked += LogoutClicked;

        var form = new VerticalStackLayout { Spacing = 10 };
        form.Children.Add(_oldPassword);
        form.Children.Add(_newPassword);
        form.Children.Add(change);
        form.Children.Add(_status);
        form.Children.Add(logout);

        var layout = UiTheme.PageLayout();
        layout.Children.Add(UiTheme.Heading("Account settings"));
        layout.Children.Add(UiTheme.Caption($"Signed in as {_authentication.Username ?? "CyberApp user"}."));
        layout.Children.Add(UiTheme.Card(form));
        Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background };
        BackgroundColor = UiTheme.Background;
        Title = "Settings";
    }

    private async void ChangePasswordClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_oldPassword.Text) || string.IsNullOrWhiteSpace(_newPassword.Text))
        {
            _status.Text = "Enter both passwords.";
            return;
        }

        try
        {
            await _authentication.ChangePasswordAsync(new ChangePasswordRequest
            {
                OldPassword = _oldPassword.Text,
                NewPassword = _newPassword.Text
            });
            _oldPassword.Text = string.Empty;
            _newPassword.Text = string.Empty;
            _status.TextColor = UiTheme.Primary;
            _status.Text = "Password changed.";
        }
        catch (Exception exception)
        {
            _status.TextColor = UiTheme.Danger;
            _status.Text = exception.Message;
        }
    }

    private async void LogoutClicked(object? sender, EventArgs e)
    {
        try
        {
            await _authentication.SignOutAsync();
        }
        catch
        {
            // The local token is cleared by AuthenticationService even if the API is unreachable.
        }

        var window = Application.Current?.Windows.FirstOrDefault();
        if (window is not null)
            window.Page = _services.GetRequiredService<LoginPage>();
    }
}
