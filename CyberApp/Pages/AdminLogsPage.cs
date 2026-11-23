using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Shared.DTO;

namespace CyberApp.Pages;

/// <summary>Administrator: audit log viewer with filters, CSV export and the SHA-1 integrity check.</summary>
public sealed class AdminLogsPage : FormPage
{
    private const int PageSize = 40;

    private readonly AdminControllerClient _admin;
    private readonly Entry _user = UiTheme.Entry("part of a user name");
    private readonly Entry _action = UiTheme.Entry("e.g. LOGIN_FAILED");
    private readonly VerticalStackLayout _verification = new() { Spacing = 8 };
    private readonly VerticalStackLayout _rows = new() { Spacing = 8 };
    private readonly Label _count = UiTheme.Caption("");
    private int _page = 1;

    public AdminLogsPage(AdminControllerClient admin) : base("Audit log")
    {
        _admin = admin;
        Header("Administration", "Audit log", "Every security event, with a SHA-1 per row. Verify checks the whole file for changes and deleted rows.");

        var filters = new VerticalStackLayout { Spacing = 12 };
        filters.Children.Add(UiTheme.Field("User", _user));
        filters.Children.Add(UiTheme.Field("Event type", _action));
        filters.Children.Add(UiTheme.Action("Search", () => SearchAsync()));
        filters.Children.Add(UiTheme.Action("Verify integrity", VerifyAsync, UiTheme.ButtonKind.Secondary));
        filters.Children.Add(UiTheme.Action("Export CSV", ExportAsync, UiTheme.ButtonKind.Secondary));
        Body.Children.Add(UiTheme.Card(filters));

        Body.Children.Add(_verification);
        Body.Children.Add(_count);
        Body.Children.Add(_rows);
        Body.Children.Add(UiTheme.Action("Load more", LoadMoreAsync, UiTheme.ButtonKind.Link));
        EnablePullToRefresh(() => SearchAsync());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await SearchAsync();
    }

    private Task SearchAsync()
    {
        _page = 1;
        _rows.Children.Clear();
        return LoadPageAsync();
    }

    private Task LoadMoreAsync()
    {
        _page++;
        return LoadPageAsync();
    }

    private async Task LoadPageAsync()
    {
        await RunAsync(async () =>
        {
            var result = await _admin.GetAuditLogAsync(Clean(_user.Text), Clean(_action.Text), _page, PageSize);
            foreach (var entry in result.Items)
                _rows.Children.Add(CreateRow(entry));

            _count.Text = $"{result.Total} matching event(s), newest first.";
            if (result.Total == 0)
                _rows.Children.Add(UiTheme.Empty("No events match the filter."));
        });
    }

    private static View CreateRow(AuditLogEntryDto e)
    {
        var color = e.Result switch { "SUCCESS" => UiTheme.Success, "DENIED" => UiTheme.Warning, _ => UiTheme.Danger };

        var top = new HorizontalStackLayout { Spacing = 8 };
        top.Children.Add(UiTheme.Badge(e.Result, color));
        top.Children.Add(new Label { Text = e.Action, TextColor = UiTheme.Text, FontAttributes = FontAttributes.Bold, FontSize = 13, VerticalOptions = LayoutOptions.Center });

        var body = new VerticalStackLayout { Spacing = 3 };
        body.Children.Add(top);
        body.Children.Add(new Label { Text = e.Description, TextColor = UiTheme.Text, FontSize = 13, LineBreakMode = LineBreakMode.WordWrap });
        body.Children.Add(UiTheme.Caption($"#{e.Seq}  ·  {e.TimestampUtc.ToLocalTime():dd MMM yyyy HH:mm:ss}  ·  {e.User}  ·  {e.Ip}"));
        body.Children.Add(new Label { Text = "SHA-1 " + e.Sha1, TextColor = UiTheme.Muted, FontSize = 9, FontFamily = "Courier", LineBreakMode = LineBreakMode.TailTruncation });
        return UiTheme.Card(body);
    }

    private async Task VerifyAsync()
    {
        await RunAsync(async () =>
        {
            var result = await _admin.VerifyAuditLogAsync();
            _verification.Children.Clear();

            if (result.IsIntact)
            {
                Banner.ShowSuccess($"Log intact: {result.TotalRows} row(s) verified, no changes or deleted entries found.");
            }
            else
            {
                Banner.ShowError($"TAMPERING DETECTED: {result.Findings.Count} finding(s) in {result.TotalRows} row(s).");
                foreach (var finding in result.Findings.Take(25))
                {
                    var text = $"Line {finding.Line}" + (finding.Seq is null ? "" : $" (entry #{finding.Seq})") + $" - {finding.Kind}\n{finding.Detail}";
                    _verification.Children.Add(UiTheme.Card(new Label { Text = text, TextColor = UiTheme.Danger, FontSize = 13, LineBreakMode = LineBreakMode.WordWrap }));
                }
            }

            await SearchAsync();   // the verification run is itself a log entry
        });
    }

    private async Task ExportAsync()
    {
        await RunAsync(async () =>
        {
            var bytes = await _admin.ExportAuditLogAsync(Clean(_user.Text), Clean(_action.Text));
            var path = Path.Combine(FileSystem.CacheDirectory, $"audit-export-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv");
            await File.WriteAllBytesAsync(path, bytes);
            await Share.Default.RequestAsync(new ShareFileRequest { Title = "Audit log export", File = new ShareFile(path) });
        });
    }
}
