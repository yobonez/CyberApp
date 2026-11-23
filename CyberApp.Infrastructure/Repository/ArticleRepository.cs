using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.Domain.Entities;
using CyberApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Infrastructure.Repository;

internal class ArticleRepository(ApplicationDbContext dbContext)
    : Repository<Article>(dbContext), IArticleRepository
{
    public async Task<List<Article>> GetPublishedFeedAsync(
        string? categorySlug,
        string? tagSlug,
        int page,
        int pageSize)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.Author)
            .Where(a => a.Status == ArticleStatus.Published && !a.IsHoneytoken);

        if (!string.IsNullOrWhiteSpace(categorySlug))
            query = query.Where(a => a.Category.Slug == categorySlug);

        if (!string.IsNullOrWhiteSpace(tagSlug))
            query = query.Where(a => a.Tags.Any(t => t.Slug == tagSlug));

        return await query
            .OrderByDescending(a => a.PublishedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<Article?> GetPublishedBySlugWithDetailsAsync(string slug)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.Author)
            .Include(a => a.Tags)
            .FirstOrDefaultAsync(a => a.Slug == slug && a.Status == ArticleStatus.Published);
    }

    public async Task<Article?> GetByIdWithDetailsAsync(int id)
    {
        // Tracked so ArticleService can mutate properties & Tags directly before SaveChangesAsync
        return await _dbSet
            .Include(a => a.Category)
            .Include(a => a.Author)
            .Include(a => a.Tags)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<List<Article>> GetByAuthorWithCategoryAsync(string authorId)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.Author)
            .Where(a => a.AuthorId == authorId && !a.IsHoneytoken)
            .OrderByDescending(a => a.UpdatedAt)
            .ToListAsync();
    }

    public async Task<bool> SlugExistsAsync(string slug, int? excludeArticleId = null)
    {
        return await _dbSet.AnyAsync(a =>
            a.Slug == slug && (!excludeArticleId.HasValue || a.Id != excludeArticleId.Value));
    }
}