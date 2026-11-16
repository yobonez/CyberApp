using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Mappers
{
    public static class CommentMapper
    {
        public static CreateCommentDto ToDto(this CreateCommentRequest req, int articleId, string userId) =>
            new(articleId, userId, req.Content);
    }
}
