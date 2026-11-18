using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

[QueryProperty(nameof(ArticleId), "articleId")]
public sealed class ArticleEditorPage : ContentPage
{
    private readonly ArticlesControllerClient _articles;
    private readonly Entry _title = UiTheme.Entry("Article title");
    private readonly Entry _summary = UiTheme.Entry("Short summary (optional)");
    private readonly Entry _categoryId = UiTheme.Entry("Category ID (default 1)", keyboard: Keyboard.Numeric);
    private readonly Entry _tags = UiTheme.Entry("Tags separated by commas");
    private readonly Editor _body = UiTheme.Editor("Write your article…", 280);
    private readonly Switch _publishNow = new() { OnColor = UiTheme.Primary };
    private readonly Label _status = UiTheme.StatusLabel();
    private bool _loadedExisting;

    public ArticleEditorPage(ArticlesControllerClient articles)
    {
        _articles = articles;
        _categoryId.Text = "1";

        var publishRow = new HorizontalStackLayout { Spacing = 10, VerticalOptions = LayoutOptions.Center };
        publishRow.Children.Add(_publishNow);
        publishRow.Children.Add(new Label { Text = "Publish now (updates only)", TextColor = UiTheme.Text, VerticalTextAlignment = TextAlignment.Center });
        var save = new Button { Text = "Save article", BackgroundColor = UiTheme.Primary, TextColor = UiTheme.Background, CornerRadius = 12 };
        save.Clicked += SaveClicked;

        var form = new VerticalStackLayout { Spacing = 10 };
        form.Children.Add(_title);
        form.Children.Add(_summary);
        form.Children.Add(_categoryId);
        form.Children.Add(_tags);
        form.Children.Add(_body);
        form.Children.Add(publishRow);
        form.Children.Add(_status);
        form.Children.Add(save);

        var layout = UiTheme.PageLayout();
        layout.Children.Add(UiTheme.Heading("Article editor"));
        layout.Children.Add(UiTheme.Caption("Create a draft or update an article you own. Category ID 1 is used by default; use an existing category ID from your API database."));
        layout.Children.Add(UiTheme.Card(form));
        Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background };
        BackgroundColor = UiTheme.Background;
        Title = "Article editor";
    }

    public string? ArticleId { get; set; }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loadedExisting || string.IsNullOrWhiteSpace(ArticleId))
            return;
        _loadedExisting = true;
        if (!int.TryParse(ArticleId, out var articleId))
        {
            _status.Text = "Invalid article ID.";
            return;
        }
        try
        {
            var article = await _articles.GetForManagementAsync(articleId);
            if (article is null)
            {
                _status.Text = "Article not found.";
                return;
            }

            _title.Text = article.Title;
            _summary.Text = article.Summary;
            _body.Text = article.Content;
            _tags.Text = string.Join(", ", article.Tags);
            _categoryId.Text = article.CategoryId.ToString();
            _status.Text = "Existing article loaded.";
        }
        catch (Exception exception)
        {
            _status.Text = exception.Message;
            _status.TextColor = UiTheme.Danger;
        }
    }

    private async void SaveClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_title.Text) || string.IsNullOrWhiteSpace(_body.Text))
        {
            _status.Text = "Enter both a title and article content.";
            return;
        }
        if (!int.TryParse(_categoryId.Text, out var categoryId) || categoryId < 1)
        {
            _status.Text = "Enter a valid category ID.";
            return;
        }

        var tags = (_tags.Text ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        try
        {
            if (string.IsNullOrWhiteSpace(ArticleId))
            {
                await _articles.CreateAsync(new CreateArticleRequest(
                    _title.Text.Trim(),
                    string.IsNullOrWhiteSpace(_summary.Text) ? null : _summary.Text.Trim(),
                    _body.Text,
                    categoryId,
                    tags));
            }
            else
            {
                if (!int.TryParse(ArticleId, out var articleId))
                {
                    _status.Text = "Invalid article ID.";
                    return;
                }
                var existing = await _articles.GetForManagementAsync(articleId);
                if (existing is null)
                {
                    _status.Text = "The article no longer exists.";
                    return;
                }
                await _articles.UpdateAsync(existing.Id, new UpdateArticleRequest(
                    _title.Text.Trim(),
                    string.IsNullOrWhiteSpace(_summary.Text) ? null : _summary.Text.Trim(),
                    _body.Text,
                    categoryId,
                    tags,
                    _publishNow.IsToggled));
            }

            _status.TextColor = UiTheme.Primary;
            _status.Text = "Article saved.";
            await DisplayAlertAsync("Saved", "Your article was saved.", "OK");
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception exception)
        {
            _status.TextColor = UiTheme.Danger;
            _status.Text = exception.Message;
        }
    }
}
