using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.APIClient;

/// <summary>
/// Shared HTTP pipeline for controller clients: JSON, bearer token, consistent errors and automatic session refresh
/// (a 401 on an authenticated call triggers one refresh-token exchange and one retry).
/// </summary>
public abstract class BaseClient(HttpClient httpClient, ITokenStore tokenStore)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly SemaphoreSlim RefreshGate = new(1, 1);

    /// <summary>Raised when the server ended the session (inactivity, logout elsewhere, password change...).</summary>
    public static event Action? SessionExpired;

    /// <summary>Raised for every request: the app uses it as "the user is active" for its own inactivity timer.</summary>
    public static event Action? RequestSent;

    protected HttpClient HttpClient { get; } = httpClient;
    public Uri ApiBaseAddress => HttpClient.BaseAddress
        ?? throw new InvalidOperationException("The API HttpClient.BaseAddress has not been configured.");

    protected Task<T?> GetAsync<T>(string uri, CancellationToken cancellationToken = default) =>
        SendForResultAsync<T>(HttpMethod.Get, uri, null, cancellationToken);

    protected Task<T?> PostAsync<T>(string uri, object body, CancellationToken cancellationToken = default) =>
        SendForResultAsync<T>(HttpMethod.Post, uri, body, cancellationToken);

    protected Task<T?> PostAsync<T>(string uri, CancellationToken cancellationToken = default) =>
        SendForResultAsync<T>(HttpMethod.Post, uri, null, cancellationToken);

    protected Task<T?> PutAsync<T>(string uri, object body, CancellationToken cancellationToken = default) =>
        SendForResultAsync<T>(HttpMethod.Put, uri, body, cancellationToken);

    protected Task PostAsync(string uri, object body, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, uri, body, cancellationToken);

    protected Task PostAsync(string uri, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, uri, null, cancellationToken);

    protected Task PutAsync(string uri, object body, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, uri, body, cancellationToken);

    protected Task DeleteAsync(string uri, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, uri, null, cancellationToken);

    // Every await below uses ConfigureAwait(false): this is library code, it must not hop back to the UI thread.
    // (On Android, network/stream work continued on the main thread throws NetworkOnMainThreadException.)

    protected async Task<string> GetTextAsync(string uri, CancellationToken cancellationToken = default)
    {
        using var response = await SendCoreAsync(HttpMethod.Get, uri, null, cancellationToken).ConfigureAwait(false);
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    protected async Task<byte[]> GetBytesAsync(string uri, CancellationToken cancellationToken = default)
    {
        using var response = await SendCoreAsync(HttpMethod.Get, uri, null, cancellationToken).ConfigureAwait(false);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<T?> SendForResultAsync<T>(HttpMethod method, string uri, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, uri, body, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NoContent)
            return default;

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(responseBody))
            return default;

        // ASP.NET Core writes string results as plain text rather than JSON strings.
        if (typeof(T) == typeof(string))
        {
            string value;
            try { value = JsonSerializer.Deserialize<string>(responseBody, JsonOptions) ?? string.Empty; }
            catch (JsonException) { value = responseBody; }
            return (T)(object)value;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(responseBody, JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"The API response for '{uri}' could not be read as {typeof(T).Name}.", exception);
        }
    }

    private async Task SendAsync(HttpMethod method, string uri, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, uri, body, cancellationToken).ConfigureAwait(false);
        _ = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string uri, object? body, CancellationToken cancellationToken)
    {
        RequestSent?.Invoke();

        var token = await tokenStore.GetTokenAsync().ConfigureAwait(false);
        var response = await SendOnceAsync(method, uri, body, token, cancellationToken).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.Unauthorized && !string.IsNullOrEmpty(token) && !IsCredentialEndpoint(uri))
        {
            // The access token expired (or the session ended): try the refresh token once, then retry the call.
            response.Dispose();
            if (await TryRefreshAsync(token, cancellationToken).ConfigureAwait(false))
            {
                var newToken = await tokenStore.GetTokenAsync().ConfigureAwait(false);
                response = await SendOnceAsync(method, uri, body, newToken, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await tokenStore.ClearTokenAsync().ConfigureAwait(false);
                SessionExpired?.Invoke();
                throw new ApiException(HttpStatusCode.Unauthorized, "Your session has expired. Sign in again.",
                    code: "auth.session_expired");
            }
        }

        if (response.IsSuccessStatusCode)
            return response;

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var problem = ParseProblem(responseBody);
        var exception = new ApiException(response.StatusCode, problem.Message, responseBody, problem.Code, problem.RetryAfterSeconds);
        response.Dispose();
        throw exception;
    }

    private async Task<HttpResponseMessage> SendOnceAsync(HttpMethod method, string uri, object? body, string? token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, uri);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Default completion option = the whole body is read (buffered) inside HttpClient, on a background thread.
        // Disposing a response whose body was NOT read makes Android drain the socket on the calling thread.
        return await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Exchanges the refresh token for a new pair. Single flight: parallel 401s trigger one refresh.
    /// Returns false only when the server rejects the refresh token; network errors propagate (the user stays signed in).
    /// </summary>
    private async Task<bool> TryRefreshAsync(string failedAccessToken, CancellationToken cancellationToken)
    {
        await RefreshGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var current = await tokenStore.GetTokenAsync().ConfigureAwait(false);
            if (!string.IsNullOrEmpty(current) && current != failedAccessToken)
                return true; // another call already refreshed

            var refreshToken = await tokenStore.GetRefreshTokenAsync().ConfigureAwait(false);
            if (string.IsNullOrEmpty(refreshToken))
                return false;

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/Auth/refresh")
            {
                Content = JsonContent.Create(new RefreshRequest { RefreshToken = refreshToken }, options: JsonOptions)
            };
            using var response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return false;

            var session = JsonSerializer.Deserialize<LoginResponseDto>(
                await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false), JsonOptions);
            if (session is null || string.IsNullOrEmpty(session.AccessToken))
                return false;

            await tokenStore.SetTokensAsync(session.AccessToken, session.RefreshToken).ConfigureAwait(false);
            return true;
        }
        finally
        {
            RefreshGate.Release();
        }
    }

    // Calls where a 401 means "wrong credentials / bad code", not "access token expired".
    private static bool IsCredentialEndpoint(string uri) =>
        uri.Equals("api/Auth", StringComparison.OrdinalIgnoreCase) ||
        uri.StartsWith("api/Auth/login", StringComparison.OrdinalIgnoreCase) ||
        uri.StartsWith("api/Auth/register", StringComparison.OrdinalIgnoreCase) ||
        uri.StartsWith("api/Auth/refresh", StringComparison.OrdinalIgnoreCase) ||
        uri.StartsWith("api/Auth/forgotPassword", StringComparison.OrdinalIgnoreCase) ||
        uri.StartsWith("api/Auth/sendResetPassword", StringComparison.OrdinalIgnoreCase);

    private static (string Message, string? Code, int? RetryAfterSeconds) ParseProblem(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return ("The API request failed.", null, null);

        try
        {
            using var document = JsonDocument.Parse(responseBody);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return (Truncate(responseBody), null, null);

            var code = root.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;
            int? retry = root.TryGetProperty("retryAfterSeconds", out var r) && r.ValueKind == JsonValueKind.Number ? r.GetInt32() : null;

            // Validation problems: list the individual messages (they say what is wrong with the new password).
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(p => p.Value.ValueKind == JsonValueKind.Array ? p.Value.EnumerateArray() : [])
                    .Where(v => v.ValueKind == JsonValueKind.String)
                    .Select(v => v.GetString()!)
                    .ToList();
                if (messages.Count > 0)
                    return (string.Join(" ", messages), code, retry);
            }

            foreach (var name in new[] { "detail", "title", "message" })
            {
                if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                    return (value.GetString()!, code, retry);
            }
        }
        catch (JsonException)
        {
            // plain-text error body
        }

        return (Truncate(responseBody), null, null);
    }

    private static string Truncate(string text) => text.Length <= 500 ? text : text[..500];
}
