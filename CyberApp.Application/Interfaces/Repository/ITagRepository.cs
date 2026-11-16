using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Repository;

public interface ITagRepository : IRepository<Tag>
{
    Task<List<Tag>> GetBySlugsAsync(IEnumerable<string> slugs);
}
