namespace CyberApp.Shared.Requests;

public record CreateArticleRequest(
    string Title,
    string? Summary,
    string Content,
    int CategoryId,
    List<string> Tags);

public record UpdateArticleRequest(
    string Title,
    string? Summary,
    string Content,
    int CategoryId,
    List<string> Tags,
    bool PublishNow);
