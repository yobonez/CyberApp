using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CyberApp.APIClient;

/// <summary>
/// Shared HTTP pipeline for controller clients: JSON serialization, bearer token
/// injection, cancellation and consistent API error messages.
/// </summary>
public abstract class BaseClient(HttpClient httpClient, ITokenStore tokenStore)
{
    public delegate void TriggerLogout();
    public event TriggerLogout? OnSessionExpired;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected HttpClient HttpClient { get; } = httpClient;
    public Uri ApiBaseAddress => HttpClient.BaseAddress
        ?? throw new InvalidOperationException("The API HttpClient.BaseAddress has not been configured.");

    protected Task<T?> GetAsync<T>(string uri, CancellationToken cancellationToken = default) =>
        SendForResultAsync<T>(HttpMethod.Get, uri, null, cancellationToken);

    protected Task<T?> PostAsync<T>(string uri, object body, CancellationToken cancellationToken = default) =>
        SendForResultAsync<T>(HttpMethod.Post, uri, body, cancellationToken);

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

    protected async Task<string> GetTextAsync(string uri, CancellationToken cancellationToken = default)
    {
        using var response = await SendCoreAsync(HttpMethod.Get, uri, null, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private async Task<T?> SendForResultAsync<T>(
        HttpMethod method,
        string uri,
        object? body,
        CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, uri, body, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent)
            return default;

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(responseBody))
            return default;

        // ASP.NET Core writes string results (for example, JWT tokens and
        // verification confirmations) as plain text rather than JSON strings.
        if (typeof(T) == typeof(string))
        {
            string value;
            try
            {
                value = JsonSerializer.Deserialize<string>(responseBody, JsonOptions) ?? string.Empty;
            }
            catch (JsonException)
            {
                value = responseBody;
            }

            return (T)(object)value;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(responseBody, JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"The API response for '{uri}' could not be read as {typeof(T).Name}.", exception);
        }
    }

    private async Task SendAsync(
        HttpMethod method,
        string uri,
        object? body,
        CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, uri, body, cancellationToken);
        // Read the response so the connection can be returned to the pool promptly.
        _ = await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(
        HttpMethod method,
        string uri,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, uri);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        var token = await tokenStore.GetTokenAsync();
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await HttpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.IsSuccessStatusCode)
            return response;

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            OnSessionExpired?.Invoke();

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = ExtractErrorMessage(responseBody);
        var exception = new ApiException(response.StatusCode, message, responseBody);

        response.Dispose();
        throw exception;
    }

    private static string ExtractErrorMessage(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return "The API request failed.";

        try
        {
            using var document = JsonDocument.Parse(responseBody);
            var root = document.RootElement;
            foreach (var name in new[] { "detail", "title", "message" })
            {
                if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                    return value.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Some endpoints intentionally return a plain-text error body.
        }

        return responseBody.Length <= 500 ? responseBody : responseBody[..500];
    }
}
