using CyberApp.Controls;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

/// <summary>
/// Change password: current password, new password typed twice, CAPTCHA. Used voluntarily (Settings) and as the
/// mandatory first screen after signing in with a one-time password or with an expired password.
/// </summary>
public sealed class ChangePasswordPage : FormPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly TurnstileChallengeView _turnstile;
    private readonly Entry _old = UiTheme.Entry("Current or one-time password", password: true);
    private readonly Entry _new = UiTheme.Entry("New password", password: true);
    private readonly Entry _confirm = UiTheme.Entry("Repeat the new password", password: true);

    public ChangePasswordPage(IAuthenticationService authentication, IServiceProvider services, TurnstileChallengeView turnstile)
        : base("Change password")
    {
        _authentication = authentication;
        _services = services;
        _turnstile = turnstile;

        Header("Account security", "Choose a new password");

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.Field("Current password", _old));
        form.Children.Add(UiTheme.Field("New password", _new,
            "At least 15 characters. No keyboard sequences (qwerty) or runs (1234, abcd), no common passwords, " +
            "nothing you used before. A passphrase of a few unrelated words works well."));
        form.Children.Add(UiTheme.Field("Repeat new password", _confirm));
        form.Children.Add(UiTheme.Field("Security check", _turnstile));
        form.Children.Add(UiTheme.Action("Change password", ChangeAsync));
        Body.Children.Add(UiTheme.Card(form));
    }

    /// <summary>First sign-in with a one-time password / expired password: nothing else is allowed until this is done.</summary>
    public bool Forced { get; set; }

    /// <summary>The password just typed at sign-in (the one-time password), so the user does not have to type it again.</summary>
    public string? KnownOldPassword { get; set; }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (Forced)
        {
            Banner.ShowWarning(KnownOldPassword is null
                ? "You must set your own password before you can continue. Enter the password you signed in with as the current password."
                : "You signed in with a one-time password. You must set your own password before you can continue.");
        }

        if (!string.IsNullOrEmpty(KnownOldPassword) && string.IsNullOrEmpty(_old.Text))
            _old.Text = KnownOldPassword;

        await LoadTurnstileAsync();
    }

    private async Task LoadTurnstileAsync()
    {
        try { await _turnstile.LoadAsync(); }
        catch (Exception) { Banner.ShowError("Could not load the security check. Is the API reachable?"); }
    }

    private async Task ChangeAsync()
    {
        if (string.IsNullOrWhiteSpace(_old.Text) || string.IsNullOrWhiteSpace(_new.Text) || string.IsNullOrWhiteSpace(_confirm.Text))
        {
            Banner.ShowError("Fill in all three password fields.");
            return;
        }

        if (_new.Text != _confirm.Text)
        {
            Banner.ShowError("The new password and its repetition do not match.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_turnstile.Token))
        {
            Banner.ShowError("Complete the security check first.");
            return;
        }

        var succeeded = await RunAsync(() => _authentication.ChangePasswordAsync(new ChangePasswordRequest
        {
            OldPassword = _old.Text,
            NewPassword = _new.Text,
            ConfirmNewPassword = _confirm.Text,
            TurnstileToken = _turnstile.Token
        }));

        if (!succeeded)
        {
            await LoadTurnstileAsync();   // the CAPTCHA token was used up
            return;
        }

        _old.Text = _new.Text = _confirm.Text = string.Empty;
        if (Forced)
        {
            AppNavigation.OpenWorkspace(_services);
        }
        else
        {
            await DisplayAlertAsync("Password changed", "Your password was changed. Other sessions were signed out.", "OK");
            await Navigation.PopAsync();
        }
    }
}