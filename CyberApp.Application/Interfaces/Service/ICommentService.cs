using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface ICommentService
{
    // Reader Use Cases
    Task<List<CommentDto>> GetArticleCommentsAsync(int articleId);
    Task<CommentDto> AddCommentAsync(CreateCommentDto dto);
    Task<bool> DeleteOwnCommentAsync(int commentId, string userId);
}
