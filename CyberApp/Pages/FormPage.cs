using CyberApp.APIClient;
using CyberApp.Controls;
using CyberApp.Infrastructure;

namespace CyberApp.Pages;

/// <summary>
/// Common skeleton of every screen: scrollable dark page, heading, one status banner, a busy indicator and
/// <see cref="RunAsync"/> which turns API failures into a readable message instead of an unhandled exception.
/// </summary>
public abstract class FormPage : ContentPage
{
    private readonly ActivityIndicator _busy = new() { Color = UiTheme.Primary, IsRunning = false, IsVisible = false, HeightRequest = 28 };

    protected FormPage(string title)
    {
        Title = title;
        BackgroundColor = UiTheme.Background;
        Body = UiTheme.PageLayout();
        Content = new ScrollView { Content = Body, BackgroundColor = UiTheme.Background };
    }

    protected VerticalStackLayout Body { get; }
    protected StatusBanner Banner { get; } = new();

    protected void Header(string overline, string heading, string? caption = null)
    {
        Body.Children.Add(new Label { Text = overline.ToUpperInvariant(), TextColor = UiTheme.Primary, FontSize = 12, CharacterSpacing = 2, FontAttributes = FontAttributes.Bold });
        Body.Children.Add(UiTheme.Heading(heading, 28));
        if (caption is not null)
            Body.Children.Add(UiTheme.Caption(caption));
        Body.Children.Add(Banner);
        Body.Children.Add(_busy);
    }

    /// <summary>Runs <paramref name="work"/> with a busy indicator; errors are shown in the banner.</summary>
    protected async Task<bool> RunAsync(Func<Task> work)
    {
        Banner.Hide();
        _busy.IsVisible = _busy.IsRunning = true;
        try
        {
            await work();
            return true;
        }
        catch (ApiException exception)
        {
            Banner.ShowError(exception.Message);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            Banner.ShowError("Cannot reach the server. Check your connection and try again.");
        }
        catch (Exception)
        {
            Banner.ShowError("Something went wrong. Please try again.");
        }
        finally
        {
            _busy.IsRunning = _busy.IsVisible = false;
        }

        return false;
    }

    /// <summary>Pull-to-refresh for list screens.</summary>
    protected void EnablePullToRefresh(Func<Task> reload)
    {
        var refresh = new RefreshView { Content = Content };
        refresh.Refreshing += async (_, _) =>
        {
            await reload();
            refresh.IsRefreshing = false;
        };
        Content = refresh;
    }

    protected static string Clean(string? text) => (text ?? string.Empty).Trim();
}
