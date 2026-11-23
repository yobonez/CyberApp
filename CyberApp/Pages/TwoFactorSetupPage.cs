using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

/// <summary>Enable / disable TOTP two-factor authentication: scan the QR code, confirm with a code, keep the recovery codes.</summary>
public sealed class TwoFactorSetupPage : FormPage
{
    private readonly AuthControllerClient _auth;
    private readonly VerticalStackLayout _content = new() { Spacing = 12 };

    public TwoFactorSetupPage(AuthControllerClient auth) : base("Two-factor authentication")
    {
        _auth = auth;
        Header("Account security", "Two-factor authentication");
        Body.Children.Add(_content);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ShowStatusAsync();
    }

    private async Task ShowStatusAsync()
    {
        await RunAsync(async () =>
        {
            var status = await _auth.TwoFactorStatusAsync();
            _content.Children.Clear();
            if (status?.Enabled == true)
                ShowEnabled(status.RecoveryCodesLeft);
            else
                ShowDisabled();
        });
    }

    private void ShowDisabled()
    {
        var card = new VerticalStackLayout { Spacing = 12 };
        card.Children.Add(UiTheme.Caption("Two-factor authentication is OFF. Turn it on to require a code from your authenticator app at every sign-in."));
        card.Children.Add(UiTheme.Action("Set up an authenticator app", BeginSetupAsync));
        _content.Children.Add(UiTheme.Card(card));
    }

    private async Task BeginSetupAsync()
    {
        await RunAsync(async () =>
        {
            var setup = await _auth.TwoFactorSetupAsync() ?? throw new InvalidOperationException("Empty response.");
            var png = Convert.FromBase64String(setup.QrCodePngBase64);

            var code = UiTheme.Entry("6-digit code", keyboard: Keyboard.Numeric);
            var card = new VerticalStackLayout { Spacing = 12 };
            card.Children.Add(UiTheme.SectionTitle("1. Scan"));
            card.Children.Add(UiTheme.Caption("Scan the QR code with Google Authenticator, Microsoft Authenticator, Aegis or similar."));
            card.Children.Add(new Image
            {
                Source = ImageSource.FromStream(() => new MemoryStream(png)),
                HeightRequest = 200,
                WidthRequest = 200,
                BackgroundColor = Colors.White,
                Aspect = Aspect.AspectFit,
                HorizontalOptions = LayoutOptions.Center
            });
            card.Children.Add(UiTheme.Field("Or type this key manually", new Label { Text = setup.SharedKey, TextColor = UiTheme.Text, FontFamily = "Courier", FontSize = 15 }));
            card.Children.Add(UiTheme.SectionTitle("2. Confirm"));
            card.Children.Add(UiTheme.Field("Code from the app", code));
            card.Children.Add(UiTheme.Action("Turn on two-factor authentication", async () =>
            {
                if (string.IsNullOrWhiteSpace(code.Text)) { Banner.ShowError("Enter the code from the app."); return; }
                await RunAsync(async () =>
                {
                    var result = await _auth.TwoFactorEnableAsync(new TwoFactorEnableRequest { Code = Clean(code.Text) });
                    _content.Children.Clear();
                    ShowRecoveryCodes(result?.RecoveryCodes ?? []);
                });
            }));

            _content.Children.Clear();
            _content.Children.Add(UiTheme.Card(card));
        });
    }

    private void ShowRecoveryCodes(List<string> codes)
    {
        Banner.ShowSuccess("Two-factor authentication is now ON.");
        var card = new VerticalStackLayout { Spacing = 10 };
        card.Children.Add(UiTheme.SectionTitle("Recovery codes"));
        card.Children.Add(UiTheme.Caption("Write these down now - they are shown only once. Each code works a single time if you lose your device."));
        card.Children.Add(new Label { Text = string.Join("\n", codes), TextColor = UiTheme.Text, FontFamily = "Courier", FontSize = 16, LineHeight = 1.4 });
        card.Children.Add(UiTheme.Action("Done", async () => { Banner.Hide(); await ShowStatusAsync(); }, UiTheme.ButtonKind.Secondary));
        _content.Children.Add(UiTheme.Card(card));
    }

    private void ShowEnabled(int recoveryCodesLeft)
    {
        var password = UiTheme.Entry("Your password", password: true);
        var code = UiTheme.Entry("Code or recovery code");

        var card = new VerticalStackLayout { Spacing = 12 };
        card.Children.Add(UiTheme.Badge("ENABLED", UiTheme.Success));
        card.Children.Add(UiTheme.Caption($"Recovery codes left: {recoveryCodesLeft}."));
        card.Children.Add(UiTheme.SectionTitle("Turn off"));
        card.Children.Add(UiTheme.Field("Password", password));
        card.Children.Add(UiTheme.Field("Code", code));
        card.Children.Add(UiTheme.Action("Turn off two-factor authentication", async () =>
        {
            if (string.IsNullOrWhiteSpace(password.Text) || string.IsNullOrWhiteSpace(code.Text)) { Banner.ShowError("Enter your password and a code."); return; }
            if (await RunAsync(() => _auth.TwoFactorDisableAsync(new TwoFactorDisableRequest { Password = password.Text, Code = Clean(code.Text) })))
                await ShowStatusAsync();
        }, UiTheme.ButtonKind.Danger));

        _content.Children.Add(UiTheme.Card(card));
    }
}
