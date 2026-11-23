using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Repository;

public interface ICategoryRepository : IRepository<Category>
{
    Task<List<Category>> GetAllOrderedAsync();
    Task<Category?> GetBySlugAsync(string slug);
    Task<bool> SlugExistsAsync(string slug, int? excludeCategoryId = null);
    Task<bool> HasArticlesAsync(int categoryId);
}
