using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

/// <summary>Administrator: security alerts (messages in the admin panel) and the runtime security settings.</summary>
public sealed class AdminSecurityPage : FormPage
{
    private readonly AdminControllerClient _admin;
    private readonly VerticalStackLayout _alerts = new() { Spacing = 10 };
    private readonly Switch _sequence = new() { OnColor = UiTheme.Primary };
    private readonly Entry _validity = UiTheme.Entry("90", keyboard: Keyboard.Numeric);
    private readonly Entry _inactivity = UiTheme.Entry("15", keyboard: Keyboard.Numeric);
    private readonly Entry _maxFailed = UiTheme.Entry("5", keyboard: Keyboard.Numeric);

    public AdminSecurityPage(AdminControllerClient admin) : base("Security")
    {
        _admin = admin;
        Header("Administration", "Security", "Open alerts and the policies that apply to every user.");

        Body.Children.Add(UiTheme.SectionTitle("Open alerts"));
        Body.Children.Add(_alerts);

        var row = new HorizontalStackLayout { Spacing = 12 };
        row.Children.Add(_sequence);
        row.Children.Add(new Label { Text = "Block keyboard sequences and ascending runs (qwerty, asdf, 1234, abcd)", TextColor = UiTheme.Text, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap, WidthRequest = 250 });

        var settings = new VerticalStackLayout { Spacing = 12 };
        settings.Children.Add(UiTheme.SectionTitle("Policies"));
        settings.Children.Add(row);
        settings.Children.Add(UiTheme.Field("Password validity (days)", _validity, "0 = passwords never expire. A new password restarts the clock."));
        settings.Children.Add(UiTheme.Field("Sign out after inactivity (minutes)", _inactivity));
        settings.Children.Add(UiTheme.Field("Failed logins before lock", _maxFailed, "The account is then locked for 15 minutes."));
        settings.Children.Add(UiTheme.Action("Save settings", SaveAsync));
        Body.Children.Add(UiTheme.Card(settings));

        EnablePullToRefresh(LoadAsync);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var settings = await _admin.GetSettingsAsync();
            if (settings is not null)
            {
                _sequence.IsToggled = settings.SequenceValidatorEnabled;
                _validity.Text = settings.PasswordValidityDays.ToString();
                _inactivity.Text = settings.InactivityTimeoutMinutes.ToString();
                _maxFailed.Text = settings.MaxFailedLoginAttempts.ToString();
            }

            var alerts = await _admin.GetAlertsAsync(onlyUnacknowledged: true);
            _alerts.Children.Clear();
            if (alerts.Count == 0)
                _alerts.Children.Add(UiTheme.Empty("No open alerts."));
            foreach (var alert in alerts)
                _alerts.Children.Add(CreateAlertCard(alert));
        });
    }

    private View CreateAlertCard(AlertDto alert)
    {
        var color = alert.Severity switch
        {
            "Critical" => UiTheme.Danger,
            "High" => Color.FromArgb("#FF9F6B"),
            "Medium" => UiTheme.Warning,
            _ => UiTheme.Muted
        };

        var header = new HorizontalStackLayout { Spacing = 8 };
        header.Children.Add(UiTheme.Badge(alert.Severity.ToUpperInvariant(), color));
        header.Children.Add(new Label { Text = alert.Type, TextColor = UiTheme.Text, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center });

        var body = new VerticalStackLayout { Spacing = 6 };
        body.Children.Add(header);
        body.Children.Add(new Label { Text = alert.Message, TextColor = UiTheme.Text, FontSize = 14, LineBreakMode = LineBreakMode.WordWrap });
        body.Children.Add(UiTheme.Caption($"{alert.CreatedAtUtc.ToLocalTime():dd MMM yyyy HH:mm:ss}" +
            (string.IsNullOrEmpty(alert.UserName) ? "" : $"  ·  {alert.UserName}") +
            (string.IsNullOrEmpty(alert.Ip) ? "" : $"  ·  {alert.Ip}")));

        var acknowledge = UiTheme.Action("Acknowledge", async () =>
        {
            if (await RunAsync(() => _admin.AcknowledgeAlertAsync(alert.Id)))
                await LoadAsync();
        }, UiTheme.ButtonKind.Secondary);
        acknowledge.HeightRequest = 36;
        acknowledge.FontSize = 12;
        acknowledge.HorizontalOptions = LayoutOptions.Start;
        body.Children.Add(acknowledge);

        var card = UiTheme.Card(body);
        card.Stroke = color;
        return card;
    }

    private async Task SaveAsync()
    {
        if (!int.TryParse(_validity.Text, out var validity) || validity < 0 ||
            !int.TryParse(_inactivity.Text, out var inactivity) || inactivity < 1 ||
            !int.TryParse(_maxFailed.Text, out var maxFailed) || maxFailed < 1)
        {
            Banner.ShowError("Enter whole numbers: validity 0 or more, inactivity and failed logins 1 or more.");
            return;
        }

        if (await RunAsync(async () => await _admin.UpdateSettingsAsync(new UpdateSecuritySettingsRequest
        {
            SequenceValidatorEnabled = _sequence.IsToggled,
            PasswordValidityDays = validity,
            InactivityTimeoutMinutes = inactivity,
            MaxFailedLoginAttempts = maxFailed
        })))
        {
            Banner.ShowSuccess("Settings saved. They apply immediately.");
        }
    }
}
