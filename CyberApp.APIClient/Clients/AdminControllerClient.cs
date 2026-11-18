using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.APIClient.Clients;

public sealed class AdminControllerClient(HttpClient httpClient, ITokenStore tokenStore)
    : BaseClient(httpClient, tokenStore)
{
    public async Task<List<UserDto>> GetReadersAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<UserDto>>("api/Admin/readers", cancellationToken) ?? [];

    public async Task<List<UserDto>> GetRedactorsAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<UserDto>>("api/Admin/redactors", cancellationToken) ?? [];

    public async Task AddReaderAsync(AddUserRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync("api/Admin/readers", request, cancellationToken);

    public async Task AddRedactorAsync(AddUserRequest request, CancellationToken cancellationToken = default) =>
        await PostAsync("api/Admin/redactors", request, cancellationToken);
}
