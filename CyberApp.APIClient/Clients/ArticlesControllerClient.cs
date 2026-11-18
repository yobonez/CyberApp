using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.APIClient.Clients;

public sealed class ArticlesControllerClient(HttpClient httpClient, ITokenStore tokenStore)
    : BaseClient(httpClient, tokenStore)
{
    private const string Controller = "api/Articles";

    public async Task<List<ArticleSummaryDto>> GetFeedAsync(
        string? category = null,
        string? tag = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = $"?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(category)) query += $"&category={Uri.EscapeDataString(category)}";
        if (!string.IsNullOrWhiteSpace(tag)) query += $"&tag={Uri.EscapeDataString(tag)}";
        return await GetAsync<List<ArticleSummaryDto>>(Controller + query, cancellationToken) ?? [];
    }

    public async Task<ArticleDetailDto?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        await GetAsync<ArticleDetailDto>($"{Controller}/{Uri.EscapeDataString(slug)}", cancellationToken);

    public async Task<ArticleDetailDto?> GetForManagementAsync(int id, CancellationToken cancellationToken = default) =>
        await GetAsync<ArticleDetailDto>($"{Controller}/manage/{id}", cancellationToken);

    public async Task<List<ArticleSummaryDto>> GetMyArticlesAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<ArticleSummaryDto>>($"{Controller}/mine", cancellationToken) ?? [];

    public async Task<ArticleDetailDto?> CreateAsync(CreateArticleRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync<ArticleDetailDto>(Controller, request, cancellationToken);

    public async Task<ArticleDetailDto?> UpdateAsync(int id, UpdateArticleRequest request, CancellationToken cancellationToken = default) =>
        await PutAsync<ArticleDetailDto>($"{Controller}/{id}", request, cancellationToken);

    public Task DeleteAsync(int id, CancellationToken cancellationToken = default) =>
        DeleteAsync($"{Controller}/{id}", cancellationToken);
}
