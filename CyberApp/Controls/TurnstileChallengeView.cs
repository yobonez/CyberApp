using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;

namespace CyberApp.Controls;

/// <summary>
/// Displays the challenge document fetched from the API and intercepts the
/// cyberapp:// callback emitted after Cloudflare verifies the user.
/// </summary>
public sealed class TurnstileChallengeView : ContentView
{
    private readonly StaticControllerClient _staticClient;
    private readonly WebView _webView;
    private bool _isLoading;

    public TurnstileChallengeView(StaticControllerClient staticClient)
    {
        _staticClient = staticClient;
        _webView = new WebView
        {
            HeightRequest = 96,
            BackgroundColor = Colors.Transparent,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center
        };
        _webView.Navigating += HandleWebNavigating;

        Content = new Border
        {
            Content = _webView,
            Padding = new Thickness(6, 2),
            BackgroundColor = UiTheme.SurfaceAlt,
            Stroke = Color.FromArgb("#34425C"),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 }
        };
    }

    public string? Token { get; private set; }
    public event Action<string>? TokenReceived;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_isLoading)
            return;

        _isLoading = true;
        Token = null;
        try
        {
            var html = await _staticClient.GetTurnstileChallengeAsync(cancellationToken);
            var baseUrl = _staticClient.ApiBaseAddress.GetLeftPart(UriPartial.Authority) + "/";
            _webView.Source = new HtmlWebViewSource { Html = html, BaseUrl = baseUrl };
        }
        finally
        {
            _isLoading = false;
        }
    }

    public Task ResetAsync(CancellationToken cancellationToken = default) => LoadAsync(cancellationToken);

    private void HandleWebNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Scheme, "cyberapp", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(uri.Host, "turnstile", StringComparison.OrdinalIgnoreCase))
            return;

        e.Cancel = true;
        var token = GetQueryValue(uri.Query, "token");
        if (!string.IsNullOrWhiteSpace(token))
        {
            Token = token;
            TokenReceived?.Invoke(token);
        }
    }

    private static string? GetQueryValue(string query, string name)
    {
        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = part.IndexOf('=');
            if (separator < 0)
                continue;

            var key = Uri.UnescapeDataString(part[..separator]);
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
                return Uri.UnescapeDataString(part[(separator + 1)..].Replace('+', ' '));
        }

        return null;
    }
}
