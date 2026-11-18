using CyberApp.Controls;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

public sealed class RegisterPage : ContentPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly TurnstileChallengeView _turnstile;
    private readonly Entry _username;
    private readonly Entry _email;
    private readonly Entry _password;
    private readonly Label _status;
    private readonly Button _registerButton;

    public RegisterPage(
        IAuthenticationService authentication,
        IServiceProvider services,
        TurnstileChallengeView turnstile)
    {
        _authentication = authentication;
        _services = services;
        _turnstile = turnstile;
        _username = UiTheme.Entry("Username");
        _email = UiTheme.Entry("Email address", keyboard: Keyboard.Email);
        _password = UiTheme.Entry("Password (15 characters minimum)", password: true);
        _status = UiTheme.StatusLabel();
        _registerButton = new Button
        {
            Text = "Create account",
            TextColor = UiTheme.Background,
            BackgroundColor = UiTheme.Primary,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 50
        };
        _registerButton.Clicked += RegisterClicked;

        var layout = UiTheme.PageLayout(14);
        layout.Children.Add(new Label { Text = "CYBERAPP / NEW ACCOUNT", TextColor = UiTheme.Primary, FontSize = 12, CharacterSpacing = 2, FontAttributes = FontAttributes.Bold });
        layout.Children.Add(UiTheme.Heading("Join the community", 30));
        layout.Children.Add(UiTheme.Caption("Create a reader account. You can update your profile and password after signing in."));

        var form = new VerticalStackLayout { Spacing = 10 };
        form.Children.Add(_username);
        form.Children.Add(_email);
        form.Children.Add(_password);
        form.Children.Add(new Label { Text = "Security check", TextColor = UiTheme.Text, FontAttributes = FontAttributes.Bold, FontSize = 14 });
        form.Children.Add(_turnstile);
        form.Children.Add(_status);
        form.Children.Add(_registerButton);
        layout.Children.Add(UiTheme.Card(form));
        Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background };
        BackgroundColor = UiTheme.Background;
        Title = "Register";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await _turnstile.LoadAsync();
        }
        catch (Exception exception)
        {
            SetStatus($"Could not load the security check: {exception.Message}", true);
        }
    }

    private async void RegisterClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            SetStatus("Complete all fields.", true);
            return;
        }
        if (_password.Text.Length < 15)
        {
            SetStatus("The password must contain at least 15 characters.", true);
            return;
        }
        if (string.IsNullOrWhiteSpace(_turnstile.Token))
        {
            SetStatus("Complete the security check first.", true);
            return;
        }

        _registerButton.IsEnabled = false;
        SetStatus("Creating your account…");
        try
        {
            await _authentication.RegisterAsync(new SignUpRequest
            {
                Username = _username.Text.Trim(),
                Email = _email.Text.Trim(),
                Password = _password.Text,
                TurnstileToken = _turnstile.Token
            });
            var window = Application.Current?.Windows.FirstOrDefault();
            if (window is not null)
                window.Page = _services.GetRequiredService<AppShell>();
        }
        catch (Exception exception)
        {
            SetStatus(exception.Message, true);
            await _turnstile.ResetAsync();
        }
        finally
        {
            _registerButton.IsEnabled = true;
        }
    }

    private void SetStatus(string message, bool isError = false)
    {
        _status.Text = message;
        _status.TextColor = isError ? UiTheme.Danger : UiTheme.Muted;
    }
}
