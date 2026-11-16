using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Mappers;

public static class ArticleMapper
{
    public static CreateArticleDto ToDto(this CreateArticleRequest req, string authorId) =>
        new(req.Title, req.Summary, req.Content, req.CategoryId, req.Tags, authorId);

    public static UpdateArticleDto ToDto(this UpdateArticleRequest req, int articleId) =>
        new(articleId, req.Title, req.Summary, req.Content, req.CategoryId, req.Tags, req.PublishNow);
}
