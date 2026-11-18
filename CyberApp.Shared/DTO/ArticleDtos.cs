namespace CyberApp.Shared.DTO;

public record CreateArticleDto(
    string Title,
    string? Summary,
    string Content,
    int CategoryId,
    List<string> Tags,
    string AuthorId);

public record UpdateArticleDto(
    int Id,
    string Title,
    string? Summary,
    string Content,
    int CategoryId,
    List<string> Tags,
    bool PublishNow);

public record ArticleSummaryDto(
    int Id,
    string Title,
    string Slug,
    string? Summary,
    string CategoryName,
    string AuthorName,
    DateTime? PublishedAt);

public record ArticleDetailDto(
    int Id,
    string Title,
    string Slug,
    string? Summary,
    string Content,
    string Status,
    int CategoryId,
    string CategoryName,
    string AuthorId,
    string AuthorName,
    DateTime? PublishedAt,
    List<string> Tags);
