using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.APIClient.Clients;

public sealed class CategoriesControllerClient(HttpClient httpClient, ITokenStore tokenStore)
    : BaseClient(httpClient, tokenStore)
{
    public async Task<List<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<CategoryDto>>("api/Categories", cancellationToken) ?? [];

    public Task<CategoryDto?> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default) =>
        PostAsync<CategoryDto>("api/Categories", request, cancellationToken);
}
