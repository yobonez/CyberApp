using CyberApp.Controls;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

public sealed class RegisterPage : FormPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly TurnstileChallengeView _turnstile;
    private readonly Entry _username = UiTheme.Entry("Choose a user name");
    private readonly Entry _email = UiTheme.Entry("name@example.com", keyboard: Keyboard.Email);
    private readonly Entry _password = UiTheme.Entry("At least 15 characters", password: true);

    public RegisterPage(IAuthenticationService authentication, IServiceProvider services, TurnstileChallengeView turnstile)
        : base("Register")
    {
        _authentication = authentication;
        _services = services;
        _turnstile = turnstile;

        Header("New account", "Join the community", "Create a reader account. A long passphrase is better than a short complicated password.");

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.Field("User name", _username));
        form.Children.Add(UiTheme.Field("Email", _email));
        form.Children.Add(UiTheme.Field("Password", _password,
            "At least 15 characters; no keyboard sequences (qwerty) or runs (1234, abcd); common passwords are rejected."));
        form.Children.Add(UiTheme.Field("Security check", _turnstile));
        form.Children.Add(UiTheme.Action("Create account", RegisterAsync));
        Body.Children.Add(UiTheme.Card(form));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadTurnstileAsync();
    }

    private async Task LoadTurnstileAsync()
    {
        try { await _turnstile.LoadAsync(); }
        catch (Exception) { Banner.ShowError("Could not load the security check. Is the API reachable?"); }
    }

    private async Task RegisterAsync()
    {
        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            Banner.ShowError("Complete all fields.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_turnstile.Token))
        {
            Banner.ShowError("Complete the security check first.");
            return;
        }

        var succeeded = await RunAsync(() => _authentication.RegisterAsync(new SignUpRequest
        {
            Username = Clean(_username.Text),
            Email = Clean(_email.Text),
            Password = _password.Text,
            TurnstileToken = _turnstile.Token
        }));

        if (succeeded)
            AppNavigation.OpenWorkspace(_services);
        else
            await LoadTurnstileAsync();
    }
}
