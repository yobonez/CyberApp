using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Shared.DTO;

namespace CyberApp.Pages;

public sealed class ArticleFeedPage : ContentPage
{
    private readonly ArticlesControllerClient _articles;
    private readonly IServiceProvider _services;
    private readonly VerticalStackLayout _items = new() { Spacing = 12 };
    private readonly Label _status = UiTheme.StatusLabel();

    public ArticleFeedPage(ArticlesControllerClient articles, IServiceProvider services)
    {
        _articles = articles;
        _services = services;

        var layout = UiTheme.PageLayout();
        layout.Children.Add(new Label { Text = "CYBERAPP / DISCOVER", TextColor = UiTheme.Primary, FontSize = 12, CharacterSpacing = 2, FontAttributes = FontAttributes.Bold });
        layout.Children.Add(UiTheme.Heading("Latest articles", 30));
        layout.Children.Add(UiTheme.Caption("Explore security, privacy and technology from the CyberApp community."));
        layout.Children.Add(_status);
        layout.Children.Add(_items);

        var refresh = new RefreshView { Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background } };
        refresh.Refreshing += async (_, _) =>
        {
            await LoadArticlesAsync();
            refresh.IsRefreshing = false;
        };
        Content = refresh;
        BackgroundColor = UiTheme.Background;
        Title = "Articles";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadArticlesAsync();
    }

    private async Task LoadArticlesAsync()
    {
        _status.Text = "Loading articles…";
        _items.Children.Clear();
        try
        {
            var articles = await _articles.GetFeedAsync(page: 1, pageSize: 20);
            if (articles.Count == 0)
            {
                _status.Text = "No published articles are available yet.";
                return;
            }

            _status.Text = $"{articles.Count} article(s)";
            foreach (var article in articles)
                _items.Children.Add(CreateArticleCard(article));
        }
        catch (Exception exception)
        {
            _status.Text = exception.Message;
            _status.TextColor = UiTheme.Danger;
        }
    }

    private View CreateArticleCard(ArticleSummaryDto article)
    {
        var body = new VerticalStackLayout { Spacing = 6 };
        body.Children.Add(new Label { Text = article.CategoryName.ToUpperInvariant(), TextColor = UiTheme.Primary, FontSize = 11, CharacterSpacing = 1.5, FontAttributes = FontAttributes.Bold });
        body.Children.Add(new Label { Text = article.Title, TextColor = UiTheme.Text, FontSize = 20, FontAttributes = FontAttributes.Bold, LineBreakMode = LineBreakMode.WordWrap });
        if (!string.IsNullOrWhiteSpace(article.Summary))
            body.Children.Add(new Label { Text = article.Summary, TextColor = UiTheme.Muted, FontSize = 14, LineBreakMode = LineBreakMode.WordWrap, MaxLines = 3 });
        body.Children.Add(new Label { Text = $"By {article.AuthorName}  ·  {article.PublishedAt?.ToString("dd MMM yyyy") ?? "Recently"}", TextColor = UiTheme.Muted, FontSize = 12 });
        var button = new Button { Text = "Read article  →", BackgroundColor = Colors.Transparent, TextColor = UiTheme.Primary, HorizontalOptions = LayoutOptions.Start, Padding = new Thickness(0, 4) };
        button.Clicked += async (_, _) => await Shell.Current.GoToAsync($"{nameof(ArticleDetailPage)}?slug={Uri.EscapeDataString(article.Slug)}");
        body.Children.Add(button);
        return UiTheme.Card(body);
    }
}
