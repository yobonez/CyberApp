using CyberApp.Infrastructure;

namespace CyberApp.Controls;

/// <summary>One consistent place for success / error / info messages (replaces ad-hoc coloured labels).</summary>
public sealed class StatusBanner : Border
{
    private readonly Label _label = new() { FontSize = 14, LineBreakMode = LineBreakMode.WordWrap };

    public StatusBanner()
    {
        IsVisible = false;
        Padding = new Thickness(14, 10);
        StrokeThickness = 1;
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 };
        Content = _label;
    }

    public void ShowError(string message) => Show(message, UiTheme.Danger);
    public void ShowSuccess(string message) => Show(message, UiTheme.Success);
    public void ShowInfo(string message) => Show(message, UiTheme.Muted);
    public void ShowWarning(string message) => Show(message, UiTheme.Warning);
    public void Hide() => IsVisible = false;

    private void Show(string message, Color color)
    {
        _label.Text = message;
        _label.TextColor = color;
        Stroke = color;
        BackgroundColor = color.WithAlpha(0.12f);
        IsVisible = true;
    }
}
