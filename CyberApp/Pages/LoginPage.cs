using CyberApp.APIClient;
using CyberApp.Controls;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Errors;
using CyberApp.Shared.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.Pages;

public sealed class LoginPage : FormPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly TurnstileChallengeView _turnstile;
    private readonly Entry _email = UiTheme.Entry("name@example.com", keyboard: Keyboard.Email);
    private readonly Entry _password = UiTheme.Entry("Password", password: true);

    // Honeypot: never visible to a person, so only an automated client fills it in. The API treats any value as a bot.
    private readonly Entry _honeypot = new() { IsVisible = false, AutomationId = "website" };

    private readonly Button _signIn;
    private DateTime _lockedUntilUtc;

    public LoginPage(IAuthenticationService authentication, IServiceProvider services, TurnstileChallengeView turnstile)
        : base("Sign in")
    {
        _authentication = authentication;
        _services = services;
        _turnstile = turnstile;
        _signIn = UiTheme.Action("Sign in", SignInAsync);

        Header("CyberApp", "Welcome back", "Sign in to read, discuss and publish security-focused articles.");

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.Field("Email", _email));
        form.Children.Add(UiTheme.Field("Password", _password));
        form.Children.Add(_honeypot);
        form.Children.Add(UiTheme.Field("Security check", _turnstile));
        form.Children.Add(_signIn);
        Body.Children.Add(UiTheme.Card(form));

        Body.Children.Add(UiTheme.Action("Forgot password?", () => PushAsync<ForgotPasswordPage>(), UiTheme.ButtonKind.Link));
        Body.Children.Add(UiTheme.Action("Create an account", () => PushAsync<RegisterPage>(), UiTheme.ButtonKind.Link));
        Body.Children.Add(UiTheme.Action("Verify email", () => PushAsync<VerifyEmailPage>(), UiTheme.ButtonKind.Link));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // async void: an exception escaping from here would crash the app, so everything is guarded.
        try
        {
            if (_authentication.EndReason is { } reason)
            {
                Banner.ShowWarning(reason);   // "signed out after N minutes of inactivity"
                _authentication.EndReason = null;
            }

            await _authentication.RestoreSessionAsync();
            if (_authentication.IsAuthenticated)
            {
                if (_authentication.MustChangePassword)
                    await OpenChangePasswordAsync(null);
                else
                    AppNavigation.OpenWorkspace(_services);
                return;
            }
        }
        catch (Exception)
        {
            Banner.ShowError("Could not restore your previous session. Please sign in.");
        }

        await LoadTurnstileAsync();
    }

    private async Task LoadTurnstileAsync()
    {
        try
        {
            await _turnstile.LoadAsync();
        }
        catch (Exception)
        {
            Banner.ShowError("Could not load the security check. Is the API reachable?");
        }
    }

    private async Task SignInAsync()
    {
        if (string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            Banner.ShowError("Enter your email and password.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_turnstile.Token))
        {
            Banner.ShowError("Complete the security check first.");
            return;
        }

        var password = _password.Text;
        var succeeded = await RunAsync(async () =>
        {
            try
            {
                var response = await _authentication.SignInAsync(new LoginRequest
                {
                    Email = Clean(_email.Text),
                    Password = password,
                    TurnstileToken = _turnstile.Token,
                    Website = _honeypot.Text
                });

                _password.Text = string.Empty;
                if (response.RequiresTwoFactor)
                {
                    var page = _services.GetRequiredService<TwoFactorPage>();
                    page.TwoFactorToken = response.TwoFactorToken!;
                    await Navigation.PushAsync(page);
                }
                else if (response.MustChangePassword)
                {
                    await OpenChangePasswordAsync(password);
                }
                else
                {
                    AppNavigation.OpenWorkspace(_services);
                }
            }
            catch (ApiException exception) when (exception.Code == ErrorCodes.AccountLocked)
            {
                StartLockCountdown(exception.RetryAfterSeconds ?? 900);
            }
        });

        // A CAPTCHA token can be used once: get a fresh challenge after every attempt.
        if (!succeeded || IsLocked)
            await LoadTurnstileAsync();
    }

    private bool IsLocked => DateTime.UtcNow < _lockedUntilUtc;

    /// <summary>Exercise 2: the login screen shows how long the lock still lasts.</summary>
    private void StartLockCountdown(int seconds)
    {
        _lockedUntilUtc = DateTime.UtcNow.AddSeconds(seconds);
        _signIn.IsEnabled = false;

        void Update()
        {
            var left = _lockedUntilUtc - DateTime.UtcNow;
            Banner.ShowWarning($"Too many failed attempts. Try again in {Math.Max(0, (int)left.TotalMinutes):00}:{Math.Max(0, left.Seconds):00}.");
        }

        Update();
        Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            if (DateTime.UtcNow >= _lockedUntilUtc)
            {
                _signIn.IsEnabled = true;
                Banner.ShowInfo("The lock has expired. You can try again.");
                return false;
            }

            Update();
            return true;
        });
    }

    private async Task OpenChangePasswordAsync(string? knownOldPassword)
    {
        var page = _services.GetRequiredService<ChangePasswordPage>();
        page.Forced = true;
        page.KnownOldPassword = knownOldPassword;
        await Navigation.PushAsync(page);
    }

    private Task PushAsync<TPage>() where TPage : Page => Navigation.PushAsync(_services.GetRequiredService<TPage>());
}
