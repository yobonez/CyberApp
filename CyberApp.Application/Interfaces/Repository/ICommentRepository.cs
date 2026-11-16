using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Repository;

public interface ICommentRepository : IRepository<Comment>
{
    Task<List<Comment>> GetApprovedByArticleIdAsync(int articleId);
    Task<Comment?> GetByIdWithUserAsync(int id);
}
