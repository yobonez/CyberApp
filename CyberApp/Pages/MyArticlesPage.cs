using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.DTO;

namespace CyberApp.Pages;

public sealed class MyArticlesPage : ContentPage
{
    private readonly IAuthenticationService _authService;

    private readonly IServiceProvider _services;
    private readonly ArticlesControllerClient _articleClient;
    private readonly VerticalStackLayout _items = new() { Spacing = 12 };
    private readonly Label _status = UiTheme.StatusLabel();

    public MyArticlesPage(ArticlesControllerClient articleClient, IServiceProvider services)
    {
        _articleClient = articleClient;
        _services = services;
        _authService = _services.GetRequiredService<IAuthenticationService>()
            ?? throw new KeyNotFoundException("No such service.");


        var create = new Button { Text = "+  New article", BackgroundColor = UiTheme.Primary, TextColor = UiTheme.Background, CornerRadius = 12 };
        create.Clicked += async (_, _) => await Shell.Current.GoToAsync(nameof(ArticleEditorPage));

        var layout = UiTheme.PageLayout();
        layout.Children.Add(UiTheme.Heading("My articles", 28));
        layout.Children.Add(UiTheme.Caption("Draft and manage the articles you have authored."));
        layout.Children.Add(create);
        layout.Children.Add(_status);
        layout.Children.Add(_items);

        var refresh = new RefreshView { Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background } };
        refresh.Refreshing += async (_, _) =>
        {
            await LoadAsync();
            refresh.IsRefreshing = false;
        };
        Content = refresh;
        BackgroundColor = UiTheme.Background;
        Title = "My articles";

        _articleClient.OnSessionExpired += _articleClient_OnSessionExpired;
    }

    private async void _articleClient_OnSessionExpired()
    {
        var window = Application.Current?.Windows.FirstOrDefault();
        if (window is not null)
            window.Page = _services.GetRequiredService<LoginPage>();

        var toast = Toast.Make("", ToastDuration.Long);
        await toast.Show();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _items.Children.Clear();
        _status.Text = "Loading your articles…";
        try
        {
            var articles = await _articleClient.GetMyArticlesAsync();
            _status.Text = articles.Count == 0 ? "You have not written any articles yet." : $"{articles.Count} article(s)";
            foreach (var article in articles)
                _items.Children.Add(CreateCard(article));
        }
        catch (Exception exception)
        {
            _status.Text = exception.Message;
            _status.TextColor = UiTheme.Danger;
        }
    }

    private View CreateCard(ArticleSummaryDto article)
    {
        var content = new VerticalStackLayout { Spacing = 6 };
        content.Children.Add(new Label { Text = article.Title, TextColor = UiTheme.Text, FontSize = 18, FontAttributes = FontAttributes.Bold });
        content.Children.Add(UiTheme.Caption($"{article.CategoryName} · {article.PublishedAt?.ToString("dd MMM yyyy") ?? "Not published"}"));
        var actions = new HorizontalStackLayout { Spacing = 12 };
        var edit = new Button { Text = "Edit", BackgroundColor = Colors.Transparent, TextColor = UiTheme.Primary, HorizontalOptions = LayoutOptions.Start, Padding = new Thickness(0, 4) };
        edit.Clicked += async (_, _) => await Shell.Current.GoToAsync($"{nameof(ArticleEditorPage)}?articleId={article.Id}");
        var delete = new Button { Text = "Delete", BackgroundColor = Colors.Transparent, TextColor = UiTheme.Danger, HorizontalOptions = LayoutOptions.Start, Padding = new Thickness(0, 4) };
        delete.Clicked += async (_, _) =>
        {
            var confirmed = await DisplayAlertAsync("Delete article", $"Delete '{article.Title}'? This cannot be undone.", "Delete", "Cancel");
            if (!confirmed)
                return;

            try
            {
                await _articleClient.DeleteAsync(article.Id);
                await LoadAsync();
            }
            catch (Exception exception)
            {
                await DisplayAlertAsync("Could not delete article", exception.Message, "OK");
            }
        };
        actions.Children.Add(edit);
        actions.Children.Add(delete);
        content.Children.Add(actions);
        return UiTheme.Card(content);
    }
}
