using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.APIClient.Clients;

public sealed class CommentsControllerClient(HttpClient httpClient, ITokenStore tokenStore)
    : BaseClient(httpClient, tokenStore)
{
    public async Task<List<CommentDto>> GetCommentsAsync(int articleId, CancellationToken cancellationToken = default) =>
        await GetAsync<List<CommentDto>>($"api/articles/{articleId}/comments", cancellationToken) ?? [];

    public async Task<CommentDto?> PostCommentAsync(
        int articleId,
        CreateCommentRequest request,
        CancellationToken cancellationToken = default) =>
        await PostAsync<CommentDto>($"api/articles/{articleId}/comments", request, cancellationToken);

    public Task DeleteOwnCommentAsync(int articleId, int commentId, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/articles/{articleId}/comments/{commentId}", cancellationToken);
}
