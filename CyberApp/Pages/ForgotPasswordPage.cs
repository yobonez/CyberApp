using CyberApp.Controls;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.Pages;

public sealed class ForgotPasswordPage : FormPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly TurnstileChallengeView _turnstile;
    private readonly Entry _email = UiTheme.Entry("name@example.com", keyboard: Keyboard.Email);

    public ForgotPasswordPage(IAuthenticationService authentication, IServiceProvider services, TurnstileChallengeView turnstile)
        : base("Forgot password")
    {
        _authentication = authentication;
        _services = services;
        _turnstile = turnstile;

        Header("Account recovery", "Reset your password",
            "Enter the address of your account. If it exists, we send a reset link. The answer is the same either way.");

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.Field("Email", _email));
        form.Children.Add(UiTheme.Field("Security check", _turnstile));
        form.Children.Add(UiTheme.Action("Send reset link", SendAsync));
        form.Children.Add(UiTheme.Action("I already have a reset code", () => Navigation.PushAsync(_services.GetRequiredService<ResetPasswordPage>()), UiTheme.ButtonKind.Link));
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

    private async Task SendAsync()
    {
        if (string.IsNullOrWhiteSpace(_email.Text))
        {
            Banner.ShowError("Enter your email address.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_turnstile.Token))
        {
            Banner.ShowError("Complete the security check first.");
            return;
        }

        var succeeded = await RunAsync(() => _authentication.ForgotPasswordAsync(new ForgotPasswordRequest
        {
            Email = Clean(_email.Text),
            TurnstileToken = _turnstile.Token
        }));

        if (succeeded)
            Banner.ShowSuccess("If the account exists, a reset email has been sent.");

        await LoadTurnstileAsync();
    }
}
