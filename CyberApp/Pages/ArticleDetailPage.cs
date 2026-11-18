using CyberApp.APIClient.Clients;
using CyberApp.Infrastructure;
using CyberApp.Services;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.Pages;

[QueryProperty(nameof(Slug), "slug")]
public sealed class ArticleDetailPage : ContentPage
{
    private readonly ArticlesControllerClient _articles;
    private readonly CommentsControllerClient _comments;
    private readonly IAuthenticationService _authentication;
    private readonly VerticalStackLayout _content = new() { Spacing = 12 };
    private readonly VerticalStackLayout _commentItems = new() { Spacing = 8 };
    private readonly Editor _comment = UiTheme.Editor("Write a comment…", 90);
    private readonly Label _status = UiTheme.StatusLabel();
    private bool _loaded;

    public ArticleDetailPage(
        ArticlesControllerClient articles,
        CommentsControllerClient comments,
        IAuthenticationService authentication)
    {
        _articles = articles;
        _comments = comments;
        _authentication = authentication;

        var layout = UiTheme.PageLayout();
        layout.Children.Add(_status);
        layout.Children.Add(_content);
        var commentForm = new VerticalStackLayout { Spacing = 8 };
        commentForm.Children.Add(UiTheme.Heading("Discussion", 22));
        commentForm.Children.Add(_commentItems);
        commentForm.Children.Add(_comment);
        var post = new Button { Text = "Post comment", BackgroundColor = UiTheme.Primary, TextColor = UiTheme.Background, CornerRadius = 12 };
        post.Clicked += PostCommentClicked;
        commentForm.Children.Add(post);
        layout.Children.Add(UiTheme.Card(commentForm));
        Content = new ScrollView { Content = layout, BackgroundColor = UiTheme.Background };
        BackgroundColor = UiTheme.Background;
        Title = "Article";
    }

    public string? Slug { get; set; }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_loaded && !string.IsNullOrWhiteSpace(Slug))
            await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loaded = true;
        _status.Text = "Loading article…";
        try
        {
            var article = await _articles.GetBySlugAsync(Slug!);
            if (article is null)
            {
                _status.Text = "Article not found.";
                return;
            }

            Title = article.Title;
            _status.Text = string.Empty;
            _content.Children.Clear();
            _content.Children.Add(new Label { Text = article.CategoryName.ToUpperInvariant(), TextColor = UiTheme.Primary, FontSize = 11, CharacterSpacing = 1.5, FontAttributes = FontAttributes.Bold });
            _content.Children.Add(UiTheme.Heading(article.Title, 30));
            _content.Children.Add(UiTheme.Caption($"By {article.AuthorName} · {article.PublishedAt?.ToString("dd MMM yyyy") ?? "Draft"}"));
            if (!string.IsNullOrWhiteSpace(article.Summary))
                _content.Children.Add(new Label { Text = article.Summary, TextColor = UiTheme.Muted, FontAttributes = FontAttributes.Italic, FontSize = 16 });
            _content.Children.Add(new Label { Text = article.Content, TextColor = UiTheme.Text, FontSize = 16, LineBreakMode = LineBreakMode.WordWrap });
            if (article.Tags.Count > 0)
                _content.Children.Add(UiTheme.Caption("Tags: " + string.Join(" · ", article.Tags)));

            await LoadCommentsAsync(article.Id);
            _comment.BindingContext = article.Id;
        }
        catch (Exception exception)
        {
            _status.Text = exception.Message;
            _status.TextColor = UiTheme.Danger;
        }
    }

    private async Task LoadCommentsAsync(int articleId)
    {
        _commentItems.Children.Clear();
        var comments = await _comments.GetCommentsAsync(articleId);
        if (comments.Count == 0)
        {
            _commentItems.Children.Add(UiTheme.Caption("No comments yet. Start the discussion."));
            return;
        }

        foreach (var comment in comments)
        {
            var item = new VerticalStackLayout { Spacing = 4, Padding = new Thickness(0, 6) };
            item.Children.Add(new Label { Text = comment.AuthorName, TextColor = UiTheme.Primary, FontAttributes = FontAttributes.Bold, FontSize = 13 });
            item.Children.Add(new Label { Text = comment.Content, TextColor = UiTheme.Text, FontSize = 14 });
            item.Children.Add(new Label { Text = comment.CreatedAt.ToString("dd MMM yyyy, HH:mm"), TextColor = UiTheme.Muted, FontSize = 11 });
            _commentItems.Children.Add(item);
        }
    }

    private async void PostCommentClicked(object? sender, EventArgs e)
    {
        if (!_authentication.IsAuthenticated)
        {
            await DisplayAlertAsync("Sign in required", "Sign in to post a comment.", "OK");
            return;
        }
        if (string.IsNullOrWhiteSpace(_comment.Text) || _comment.BindingContext is not int articleId)
            return;

        try
        {
            await _comments.PostCommentAsync(articleId, new CreateCommentRequest(_comment.Text.Trim()));
            _comment.Text = string.Empty;
            await LoadCommentsAsync(articleId);
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Could not post comment", exception.Message, "OK");
        }
    }
}
