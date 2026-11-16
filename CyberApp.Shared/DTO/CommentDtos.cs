namespace CyberApp.Shared.DTO;

public record CreateCommentDto(int ArticleId, string UserId, string Content);
public record CommentDto(int Id, string AuthorName, string Content, DateTime CreatedAt);