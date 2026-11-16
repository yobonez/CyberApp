using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Domain.Entities;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Services;

public class CommentService(
    ICommentRepository commentRepository,
    IArticleRepository articleRepository,
    IUnitOfWork unitOfWork) : ICommentService
{
    public async Task<List<CommentDto>> GetArticleCommentsAsync(int articleId)
    {
        var comments = await commentRepository.GetApprovedByArticleIdAsync(articleId);
        return [.. comments.Select(MapToDto)];
    }

    public async Task<CommentDto> AddCommentAsync(CreateCommentDto dto)
    {
        // Verify the target article exists and is published
        var article = await articleRepository.GetByIdAsync(dto.ArticleId);
        if (article is null || article.Status != ArticleStatus.Published)
        {
            throw new KeyNotFoundException($"Published article with ID {dto.ArticleId} was not found.");
        }

        var comment = new Comment
        {
            ArticleId = dto.ArticleId,
            UserId = dto.UserId,
            Content = dto.Content.Trim(),
            IsApproved = true,
            CreatedAt = DateTime.UtcNow
        };

        await commentRepository.AddAsync(comment);
        await unitOfWork.SaveChangesAsync();

        // Reload with User navigation property populated so AuthorName is returned
        var created = await commentRepository.GetByIdWithUserAsync(comment.Id);
        return MapToDto(created!);
    }

    public async Task<bool> DeleteOwnCommentAsync(int commentId, string userId)
    {
        var comment = await commentRepository.GetByIdAsync(commentId);

        // Return false if comment doesn't exist OR belongs to another user
        if (comment is null || comment.UserId != userId)
        {
            return false;
        }

        commentRepository.Delete(comment);
        await unitOfWork.SaveChangesAsync();
        return true;
    }

    private static CommentDto MapToDto(Comment c) => new(
        c.Id,
        c.User?.UserName ?? "Unknown",
        c.Content,
        c.CreatedAt);
}