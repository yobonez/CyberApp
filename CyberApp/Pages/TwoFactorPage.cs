using CyberApp.Infrastructure;
using CyberApp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CyberApp.Pages;

/// <summary>Step 2 of a TOTP login: the 6-digit code from the authenticator app (or a recovery code).</summary>
public sealed class TwoFactorPage : FormPage
{
    private readonly IAuthenticationService _authentication;
    private readonly IServiceProvider _services;
    private readonly Entry _code = UiTheme.Entry("123456", keyboard: Keyboard.Text);

    public TwoFactorPage(IAuthenticationService authentication, IServiceProvider services) : base("Verification")
    {
        _authentication = authentication;
        _services = services;

        Header("Two-factor authentication", "Enter your code",
            "Open your authenticator app and type the 6-digit code. Lost your device? Use one of your recovery codes.");

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.Field("Code", _code));
        form.Children.Add(UiTheme.Action("Verify", VerifyAsync));
        Body.Children.Add(UiTheme.Card(form));
    }

    public string TwoFactorToken { get; set; } = string.Empty;

    private async Task VerifyAsync()
    {
        if (string.IsNullOrWhiteSpace(_code.Text))
        {
            Banner.ShowError("Enter the code.");
            return;
        }

        await RunAsync(async () =>
        {
            await _authentication.CompleteTwoFactorAsync(TwoFactorToken, Clean(_code.Text));
            if (_authentication.MustChangePassword)
            {
                var page = _services.GetRequiredService<ChangePasswordPage>();
                page.Forced = true;
                await Navigation.PushAsync(page);
            }
            else
            {
                AppNavigation.OpenWorkspace(_services);
            }
        });
    }
}
