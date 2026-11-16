using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IArticleService
{
    // Reader Use Cases
    Task<List<ArticleSummaryDto>> GetPublishedFeedAsync(string? categorySlug, string? tagSlug, int page, int pageSize);
    Task<ArticleDetailDto?> GetBySlugAsync(string slug);

    // Redactor Use Cases
    Task<ArticleDetailDto?> GetByIdAsync(int id);
    Task<List<ArticleSummaryDto>> GetMyArticlesAsync(string authorId);
    Task<ArticleDetailDto> CreateArticleAsync(CreateArticleDto dto);
    Task<ArticleDetailDto?> UpdateArticleAsync(UpdateArticleDto dto);
    Task<bool> DeleteArticleAsync(int id);
}
