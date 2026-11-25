using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

[QueryProperty(nameof(ArticleId), "articleId")]
public sealed class ArticleEditorPage : FormPage
{
    private readonly ArticlesControllerClient _articles;
    private readonly CategoriesControllerClient _categories;
    private readonly Entry _title = UiTheme.Entry("Article title");
    private readonly Entry _summary = UiTheme.Entry("Short summary (optional)");
    private readonly Picker _category = new() { Title = "Choose a category", TextColor = UiTheme.Text, TitleColor = UiTheme.Muted, BackgroundColor = UiTheme.SurfaceAlt, ItemDisplayBinding = new Binding(nameof(CategoryDto.Name)) };
    private readonly Entry _tags = UiTheme.Entry("security, passwords");
    private readonly Editor _body = UiTheme.Editor("Write your article…", 280);
    private readonly Switch _publishNow = new() { OnColor = UiTheme.Primary };
    private bool _loaded;

    public ArticleEditorPage(ArticlesControllerClient articles, CategoriesControllerClient categories) : base("Article editor")
    {
        _articles = articles;
        _categories = categories;

        Header("Redactor", "Article editor", "Create a draft or update an article you own.");

        var publishRow = new HorizontalStackLayout { Spacing = 10, VerticalOptions = LayoutOptions.Center };
        publishRow.Children.Add(_publishNow);
        publishRow.Children.Add(new Label { Text = "Publish (when editing an existing article)", TextColor = UiTheme.Text, VerticalTextAlignment = TextAlignment.Center });

        var form = new VerticalStackLayout { Spacing = 12 };
        form.Children.Add(UiTheme.Field("Title", _title));
        form.Children.Add(UiTheme.Field("Summary", _summary));
        form.Children.Add(UiTheme.Field("Category", _category));
        form.Children.Add(UiTheme.Field("Tags", _tags, "Separate tags with commas."));
        form.Children.Add(UiTheme.Field("Content", _body));
        form.Children.Add(publishRow);
        form.Children.Add(UiTheme.Action("Save article", SaveAsync));
        Body.Children.Add(UiTheme.Card(form));
    }

    public string? ArticleId { get; set; }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded)
            return;
        _loaded = true;

        await RunAsync(async () =>
        {
            var categories = await _categories.GetAllAsync();
            _category.ItemsSource = categories;
            if (categories.Count > 0)
                _category.SelectedIndex = 0;

            if (!int.TryParse(ArticleId, out var id))
                return;

            var article = await _articles.GetForManagementAsync(id);
            if (article is null)
            {
                Banner.ShowError("Article not found.");
                return;
            }

            _title.Text = article.Title;
            _summary.Text = article.Summary;
            _body.Text = article.Content;
            _tags.Text = string.Join(", ", article.Tags);
            _category.SelectedItem = categories.FirstOrDefault(c => c.Id == article.CategoryId);
        });
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(_title.Text) || string.IsNullOrWhiteSpace(_body.Text))
        {
            Banner.ShowError("Enter both a title and the article content.");
            return;
        }

        if (_category.SelectedItem is not CategoryDto category)
        {
            Banner.ShowError("Choose a category.");
            return;
        }

        var tags = (_tags.Text ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var summary = string.IsNullOrWhiteSpace(_summary.Text) ? null : _summary.Text.Trim();

        var saved = await RunAsync(async () =>
        {
            if (!int.TryParse(ArticleId, out var id))
            {
                await _articles.CreateAsync(new CreateArticleRequest(_title.Text.Trim(), summary, _body.Text, category.Id, tags));
            }
            else
            {
                await _articles.UpdateAsync(id, new UpdateArticleRequest(_title.Text.Trim(), summary, _body.Text, category.Id, tags, _publishNow.IsToggled));
            }
        });

        if (saved)
        {
            await DisplayAlertAsync("Saved", "Your article was saved.", "OK");
            await Shell.Current.GoToAsync("..");
        }
    }
}