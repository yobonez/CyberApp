using CyberApp.Controls;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.Pages;

public sealed class LoginPage : ContentPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly TurnstileChallengeView _turnstile;
    private readonly Entry _email;
    private readonly Entry _password;
    private readonly Label _status;
    private readonly Button _signInButton;

    public LoginPage(
        IAuthenticationService authentication,
        IServiceProvider services,
        TurnstileChallengeView turnstile)
    {
        _authentication = authentication;
        _services = services;
        _turnstile = turnstile;
        _email = UiTheme.Entry("Email address", keyboard: Keyboard.Email);
        _password = UiTheme.Entry("Password", password: true);
        _status = UiTheme.StatusLabel();
        _signInButton = new Button
        {
            Text = "Sign in",
            TextColor = UiTheme.Background,
            BackgroundColor = UiTheme.Primary,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 50
        };
        _signInButton.Clicked += SignInClicked;

        var registerButton = new Button { Text = "Create an account", BackgroundColor = Colors.Transparent, TextColor = UiTheme.Primary };
        registerButton.Clicked += async (_, _) => await Navigation.PushAsync(_services.GetRequiredService<RegisterPage>());
        var forgotButton = new Button { Text = "Forgot password?", BackgroundColor = Colors.Transparent, TextColor = UiTheme.Muted, FontSize = 13 };
        forgotButton.Clicked += async (_, _) => await Navigation.PushAsync(_services.GetRequiredService<ForgotPasswordPage>());
        var verifyButton = new Button { Text = "Verify email", BackgroundColor = Colors.Transparent, TextColor = UiTheme.Muted, FontSize = 13 };
        verifyButton.Clicked += async (_, _) => await Navigation.PushAsync(_services.GetRequiredService<VerifyEmailPage>());

        var layout = UiTheme.PageLayout(14);
        layout.Children.Add(new Label { Text = "CYBERAPP", TextColor = UiTheme.Primary, FontSize = 12, CharacterSpacing = 3, FontAttributes = FontAttributes.Bold });
        layout.Children.Add(UiTheme.Heading("Welcome back", 32));
        layout.Children.Add(UiTheme.Caption("Sign in to read, discuss and publish security-focused articles."));

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(_email);
        form.Children.Add(_password);
        form.Children.Add(new Label { Text = "Security check", TextColor = UiTheme.Text, FontAttributes = FontAttributes.Bold, FontSize = 14 });
        form.Children.Add(_turnstile);
        form.Children.Add(_status);
        form.Children.Add(_signInButton);
        form.Children.Add(registerButton);
        form.Children.Add(forgotButton);
        form.Children.Add(verifyButton);
        layout.Children.Add(UiTheme.Card(form));

        Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background };
        BackgroundColor = UiTheme.Background;
        Title = "Sign in";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _authentication.RestoreSessionAsync();
        if (_authentication.IsAuthenticated)
        {
            OpenWorkspace();
            return;
        }

        try
        {
            await _turnstile.LoadAsync();
        }
        catch (Exception exception)
        {
            _status.Text = $"Could not load the security check: {exception.Message}";
            _status.TextColor = UiTheme.Danger;
        }
    }

    private async void SignInClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            SetStatus("Enter your email and password.", true);
            return;
        }
        if (string.IsNullOrWhiteSpace(_turnstile.Token))
        {
            SetStatus("Complete the security check first.", true);
            return;
        }

        _signInButton.IsEnabled = false;
        SetStatus("Signing in…");
        try
        {
            await _authentication.SignInAsync(new LoginRequest
            {
                Email = _email.Text.Trim(),
                Password = _password.Text,
                TurnstileToken = _turnstile.Token
            });
            OpenWorkspace();
        }
        catch (Exception exception)
        {
            SetStatus(exception.Message, true);
            await _turnstile.ResetAsync();
        }
        finally
        {
            _signInButton.IsEnabled = true;
        }
    }

    private void OpenWorkspace()
    {
        var window = Application.Current?.Windows.FirstOrDefault();
        if (window is not null)
            window.Page = _services.GetRequiredService<AppShell>();
    }

    private void SetStatus(string message, bool isError = false)
    {
        _status.Text = message;
        _status.TextColor = isError ? UiTheme.Danger : UiTheme.Muted;
    }
}
