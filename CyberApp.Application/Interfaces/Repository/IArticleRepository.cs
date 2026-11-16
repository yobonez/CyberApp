using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Repository
{
    public interface IArticleRepository : IRepository<Article>
    {
        Task<List<Article>> GetPublishedFeedAsync(string? categorySlug, string? tagSlug, int page, int pageSize);
        Task<Article?> GetPublishedBySlugWithDetailsAsync(string slug);
        Task<Article?> GetByIdWithDetailsAsync(int id);
        Task<List<Article>> GetByAuthorWithCategoryAsync(string authorId);
        Task<bool> SlugExistsAsync(string slug, int? excludeArticleId = null);
    }
}
