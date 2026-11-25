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
    public static readonly Color Success = Color.FromArgb("#5BD6A0");
    public static readonly Color Warning = Color.FromArgb("#FFC857");
    public static readonly Color Border = Color.FromArgb("#26334D");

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

    // ------------------------------------------------------------------ building blocks shared by all pages

    /// <summary>A caption above an input, with an optional hint underneath: every form field looks the same.</summary>
    public static View Field(string label, View input, string? hint = null)
    {
        var field = new VerticalStackLayout { Spacing = 4 };
        field.Children.Add(new Label { Text = label, TextColor = Muted, FontSize = 12, FontAttributes = FontAttributes.Bold });
        field.Children.Add(input);
        if (hint is not null)
            field.Children.Add(new Label { Text = hint, TextColor = Muted, FontSize = 11, LineBreakMode = LineBreakMode.WordWrap });
        return field;
    }

    public static Label SectionTitle(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        TextColor = Primary,
        FontSize = 12,
        CharacterSpacing = 1.5,
        FontAttributes = FontAttributes.Bold,
        Margin = new Thickness(0, 10, 0, 0)
    };

    public enum ButtonKind { Primary, Secondary, Danger, Link }

    /// <summary>Button that runs an async handler and disables itself while it runs (no double submits).</summary>
    public static Button Action(string text, Func<Task> handler, ButtonKind kind = ButtonKind.Primary)
    {
        var button = new Button
        {
            Text = text,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = kind == ButtonKind.Link ? 40 : 48,
            BorderWidth = 1,
            TextColor = kind switch { ButtonKind.Primary => Background, ButtonKind.Danger => Danger, ButtonKind.Link => Primary, _ => Text },
            BackgroundColor = kind switch { ButtonKind.Primary => Primary, ButtonKind.Link => Colors.Transparent, _ => SurfaceAlt },
            BorderColor = kind switch { ButtonKind.Primary => Primary, ButtonKind.Danger => Danger, ButtonKind.Link => Colors.Transparent, _ => Color.FromArgb("#34425C") }
        };
        button.Clicked += async (_, _) =>
        {
            button.IsEnabled = false;
            try
            {
                await handler();
            }
            catch (Exception exception)
            {
                // Click handlers are async void: never let an exception crash the app. Pages report errors themselves
                // (FormPage.RunAsync); this only catches what slipped through.
                System.Diagnostics.Debug.WriteLine(exception);
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }

    public static Border Badge(string text, Color color) => new()
    {
        Padding = new Thickness(8, 2),
        BackgroundColor = color.WithAlpha(0.18f),
        Stroke = color,
        StrokeThickness = 1,
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
        Content = new Label { Text = text, TextColor = color, FontSize = 10, FontAttributes = FontAttributes.Bold }
    };

    public static Label Empty(string text) => new()
    {
        Text = text,
        TextColor = Muted,
        FontSize = 14,
        HorizontalTextAlignment = TextAlignment.Center,
        Margin = new Thickness(0, 20)
    };
}
