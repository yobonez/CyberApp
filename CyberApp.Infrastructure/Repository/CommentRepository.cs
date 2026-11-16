using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.Domain.Entities;
using CyberApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Infrastructure.Repository;

internal class CommentRepository(ApplicationDbContext dbContext)
    : Repository<Comment>(dbContext), ICommentRepository
{
    public async Task<List<Comment>> GetApprovedByArticleIdAsync(int articleId)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(c => c.User)
            .Where(c => c.ArticleId == articleId && c.IsApproved)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<Comment?> GetByIdWithUserAsync(int id)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == id);
    }
}