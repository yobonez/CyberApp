using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.Domain.Entities;
using CyberApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberApp.Infrastructure.Repository;

internal class TagRepository(ApplicationDbContext dbContext)
    : Repository<Tag>(dbContext), ITagRepository
{
    public async Task<List<Tag>> GetBySlugsAsync(IEnumerable<string> slugs)
    {
        return await _dbSet
            .Where(t => slugs.Contains(t.Slug))
            .ToListAsync();
    }
}