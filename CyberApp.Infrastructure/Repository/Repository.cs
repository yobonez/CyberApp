using Microsoft.EntityFrameworkCore;
using CyberApp.Infrastructure.Persistence;
using CyberApp.ApplicationService.Interfaces.Repositories;

namespace Techniak.Infrastructure.Repository;

public class Repository<T>(ApplicationDbContext dbContext) : IRepository<T>
    where T : class
{
    protected readonly ApplicationDbContext _dbContext = dbContext;
    protected readonly DbSet<T> _dbSet = dbContext.Set<T>();

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public async Task<T?> GetByIdAsync(object id)
    {
        return await _dbSet.FindAsync(id);
    }

    public async Task AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
    }

    public void Update(T entity)
    {
        _dbSet.Update(entity);
    }

    public void Delete(T entity)
    {
        _dbSet.Remove(entity);
    }

}