using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.APIClient.Clients;

/// <summary>Everything the administrator panel needs: users, runtime settings, alerts and the audit log.</summary>
public sealed class AdminControllerClient(HttpClient httpClient, ITokenStore tokenStore)
    : BaseClient(httpClient, tokenStore)
{
    private const string Controller = "api/Admin";

    // ---- users
    public async Task<List<AdminUserDto>> GetUsersAsync(string? search = null, CancellationToken cancellationToken = default) =>
        await GetAsync<List<AdminUserDto>>($"{Controller}/users" + (string.IsNullOrWhiteSpace(search) ? "" : $"?search={Uri.EscapeDataString(search)}"), cancellationToken) ?? [];

    public Task<AdminUserDto?> CreateUserAsync(AdminCreateUserRequest request, CancellationToken cancellationToken = default) =>
        PostAsync<AdminUserDto>($"{Controller}/users", request, cancellationToken);

    public Task<AdminUserDto?> UpdateUserAsync(string id, AdminUpdateUserRequest request, CancellationToken cancellationToken = default) =>
        PutAsync<AdminUserDto>($"{Controller}/users/{id}", request, cancellationToken);

    public Task DeleteUserAsync(string id, CancellationToken cancellationToken = default) => DeleteAsync($"{Controller}/users/{id}", cancellationToken);
    public Task BlockUserAsync(string id, CancellationToken cancellationToken = default) => PostAsync($"{Controller}/users/{id}/block", cancellationToken);
    public Task UnblockUserAsync(string id, CancellationToken cancellationToken = default) => PostAsync($"{Controller}/users/{id}/unblock", cancellationToken);
    public Task ResetPasswordAsync(string id, CancellationToken cancellationToken = default) => PostAsync($"{Controller}/users/{id}/reset-password", cancellationToken);
    public Task ResetTwoFactorAsync(string id, CancellationToken cancellationToken = default) => PostAsync($"{Controller}/users/{id}/reset-two-factor", cancellationToken);

    // ---- runtime security settings
    public Task<SecuritySettingsDto?> GetSettingsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<SecuritySettingsDto>($"{Controller}/settings", cancellationToken);

    public Task<SecuritySettingsDto?> UpdateSettingsAsync(UpdateSecuritySettingsRequest request, CancellationToken cancellationToken = default) =>
        PutAsync<SecuritySettingsDto>($"{Controller}/settings", request, cancellationToken);

    // ---- alerts (admin panel messages)
    public async Task<List<AlertDto>> GetAlertsAsync(bool onlyUnacknowledged, CancellationToken cancellationToken = default) =>
        await GetAsync<List<AlertDto>>($"{Controller}/alerts?onlyUnacknowledged={onlyUnacknowledged.ToString().ToLowerInvariant()}&take=50", cancellationToken) ?? [];

    public Task AcknowledgeAlertAsync(int id, CancellationToken cancellationToken = default) =>
        PostAsync($"{Controller}/alerts/{id}/acknowledge", cancellationToken);

    // ---- audit log
    public async Task<AuditLogPageDto> GetAuditLogAsync(string? user, string? action, int page = 1, int pageSize = 50, CancellationToken cancellationToken = default)
    {
        var query = $"?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(user)) query += $"&user={Uri.EscapeDataString(user)}";
        if (!string.IsNullOrWhiteSpace(action)) query += $"&action={Uri.EscapeDataString(action)}";
        return await GetAsync<AuditLogPageDto>($"{Controller}/audit-logs{query}", cancellationToken) ?? new AuditLogPageDto();
    }

    public async Task<AuditVerificationDto> VerifyAuditLogAsync(CancellationToken cancellationToken = default) =>
        await PostAsync<AuditVerificationDto>($"{Controller}/audit-logs/verify", cancellationToken) ?? new AuditVerificationDto();

    public Task<byte[]> ExportAuditLogAsync(string? user, string? action, CancellationToken cancellationToken = default)
    {
        var query = "?";
        if (!string.IsNullOrWhiteSpace(user)) query += $"user={Uri.EscapeDataString(user)}&";
        if (!string.IsNullOrWhiteSpace(action)) query += $"action={Uri.EscapeDataString(action)}&";
        return GetBytesAsync($"{Controller}/audit-logs/export{query.TrimEnd('&', '?')}", cancellationToken);
    }
}
