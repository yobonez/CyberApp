using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;
using CyberApp.ApplicationService.Mappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace CyberApp.API.Controllers;

[ApiController]
[Route("api/articles/{articleId:int}/[controller]")]
public class CommentsController(ICommentService commentService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointSummary("Get approved comments for an article")]
    public async Task<Ok<List<CommentDto>>> GetComments(int articleId)
    {
        var comments = await commentService.GetArticleCommentsAsync(articleId);
        return TypedResults.Ok(comments);
    }

    [HttpPost]
    [Authorize(Roles = "Reader,Redactor,Administrator")]
    [EndpointSummary("Post a comment on a published article")]
    public async Task<Results<Ok<CommentDto>, NotFound>> PostComment(
        int articleId,
        [FromBody] CreateCommentRequest request)
    {
        try
        {
            var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub)!;
            var comment = await commentService.AddCommentAsync(request.ToDto(articleId, userId));
            return TypedResults.Ok(comment);
        }
        catch (KeyNotFoundException)
        {
            return TypedResults.NotFound();
        }
    }

    [HttpDelete("{commentId:int}")]
    [Authorize(Roles = "Reader,Redactor,Administrator")]
    [EndpointSummary("Delete your own comment")]
    public async Task<Results<NoContent, NotFound>> DeleteOwnComment(int articleId, int commentId)
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub)!;
        var deleted = await commentService.DeleteOwnCommentAsync(commentId, userId);

        // Returns 404 if comment doesn't exist OR doesn't belong to this user
        return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
    }
}
