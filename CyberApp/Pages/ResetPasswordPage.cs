using CyberApp.Controls;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

public sealed class ResetPasswordPage : FormPage
{
    private readonly IAuthenticationService _authentication;
    private readonly TurnstileChallengeView _turnstile;
    private readonly Entry _email = UiTheme.Entry("name@example.com", keyboard: Keyboard.Email);
    private readonly Entry _code = UiTheme.Entry("Token from the e-mailed link");
    private readonly Entry _password = UiTheme.Entry("New password", password: true);
    private readonly Entry _confirm = UiTheme.Entry("Repeat the new password", password: true);

    public ResetPasswordPage(IAuthenticationService authentication, TurnstileChallengeView turnstile) : base("Reset password")
    {
        _authentication = authentication;
        _turnstile = turnstile;

        Header("Account recovery", "Choose a new password", "Enter your email, the reset token from the link and a new password.");

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.Field("Email", _email));
        form.Children.Add(UiTheme.Field("Reset token", _code));
        form.Children.Add(UiTheme.Field("New password", _password, "At least 15 characters, not used before, not a common password."));
        form.Children.Add(UiTheme.Field("Repeat new password", _confirm));
        form.Children.Add(UiTheme.Field("Security check", _turnstile));
        form.Children.Add(UiTheme.Action("Set new password", ResetAsync));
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

    private async Task ResetAsync()
    {
        if (string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_code.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            Banner.ShowError("Complete all fields.");
            return;
        }

        if (_password.Text != _confirm.Text)
        {
            Banner.ShowError("The new password and its repetition do not match.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_turnstile.Token))
        {
            Banner.ShowError("Complete the security check first.");
            return;
        }

        var succeeded = await RunAsync(() => _authentication.ResetPasswordAsync(new ResetPasswordRequest
        {
            Email = Clean(_email.Text),
            ResetCode = Clean(_code.Text),
            NewPassword = _password.Text,
            ConfirmNewPassword = _confirm.Text,
            TurnstileToken = _turnstile.Token
        }));

        if (succeeded)
        {
            _password.Text = _confirm.Text = string.Empty;
            Banner.ShowSuccess("Password reset. Go back and sign in with the new password.");
        }

        await LoadTurnstileAsync();
    }
}
