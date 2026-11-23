using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.Domain.Entities;
using CyberApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Infrastructure.Repository;

internal class CategoryRepository(ApplicationDbContext dbContext)
    : Repository<Category>(dbContext), ICategoryRepository
{
    public async Task<List<Category>> GetAllOrderedAsync() =>
        await _dbSet.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public async Task<Category?> GetBySlugAsync(string slug) =>
        await _dbSet.FirstOrDefaultAsync(c => c.Slug == slug);

    public async Task<bool> SlugExistsAsync(string slug, int? excludeCategoryId = null) =>
        await _dbSet.AnyAsync(c => c.Slug == slug && (!excludeCategoryId.HasValue || c.Id != excludeCategoryId.Value));

    public async Task<bool> HasArticlesAsync(int categoryId) =>
        await _dbContext.Articles.AnyAsync(a => a.CategoryId == categoryId);
}
