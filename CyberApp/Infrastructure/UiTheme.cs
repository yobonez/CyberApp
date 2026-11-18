namespace CyberApp.Infrastructure;

public static class UiTheme
{
    public static readonly Color Background = Color.FromArgb("#0B1020");
    public static readonly Color Surface = Color.FromArgb("#151E32");
    public static readonly Color SurfaceAlt = Color.FromArgb("#1C2942");
    public static readonly Color Primary = Color.FromArgb("#65D6C4");
    public static readonly Color Accent = Color.FromArgb("#9A8CFF");
    public static readonly Color Text = Color.FromArgb("#F2F5FC");
    public static readonly Color Muted = Color.FromArgb("#9AA8C0");
    public static readonly Color Danger = Color.FromArgb("#FF7E87");

    public static Label Heading(string text, double size = 26) => new()
    {
        Text = text,
        FontSize = size,
        FontAttributes = FontAttributes.Bold,
        TextColor = Text,
        LineBreakMode = LineBreakMode.WordWrap
    };

    public static Label Caption(string text) => new()
    {
        Text = text,
        FontSize = 13,
        TextColor = Muted,
        LineBreakMode = LineBreakMode.WordWrap
    };

    public static Entry Entry(string placeholder, bool password = false, Keyboard? keyboard = null) => new()
    {
        Placeholder = placeholder,
        IsPassword = password,
        Keyboard = keyboard ?? Keyboard.Default,
        TextColor = Text,
        PlaceholderColor = Muted,
        BackgroundColor = SurfaceAlt,
        HeightRequest = 50,
        Margin = new Thickness(0, 5)
    };

    public static Editor Editor(string placeholder, double height = 120) => new()
    {
        Placeholder = placeholder,
        TextColor = Text,
        PlaceholderColor = Muted,
        BackgroundColor = SurfaceAlt,
        HeightRequest = height,
        AutoSize = EditorAutoSizeOption.Disabled
    };

    public static Button Button(string text, Action clicked, bool secondary = false) => new()
    {
        Text = text,
        TextColor = secondary ? Text : Background,
        BackgroundColor = secondary ? SurfaceAlt : Primary,
        BorderColor = secondary ? Color.FromArgb("#34425C") : Primary,
        BorderWidth = 1,
        CornerRadius = 12,
        FontAttributes = FontAttributes.Bold,
        HeightRequest = 48,
        Command = new Command(clicked)
    };

    public static Border Card(View content) => new()
    {
        Content = content,
        Padding = 18,
        BackgroundColor = Surface,
        Stroke = Color.FromArgb("#26334D"),
        StrokeThickness = 1,
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 }
    };

    public static VerticalStackLayout PageLayout(double spacing = 14) => new()
    {
        Padding = new Thickness(22, 26),
        Spacing = spacing,
        BackgroundColor = Background
    };

    public static Label StatusLabel() => new()
    {
        TextColor = Muted,
        FontSize = 13,
        LineBreakMode = LineBreakMode.WordWrap
    };
}
