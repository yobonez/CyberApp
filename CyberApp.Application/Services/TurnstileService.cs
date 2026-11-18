using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberApp.ApplicationService.Services;

/// <summary>
/// Verifies a client-provided Turnstile response with Cloudflare's Siteverify API.
/// The secret key never leaves the server.
/// </summary>
public sealed class TurnstileService(
    HttpClient httpClient,
    IOptions<TurnstileOptions> options,
    ILogger<TurnstileService> logger) : ITurnstileService
{
    private const string VerifyUri = "https://challenges.cloudflare.com/turnstile/v0/siteverify";

    public async Task<bool> VerifyTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["secret"] = options.Value.SecretKey,
            ["response"] = token
        });

        try
        {
            using var response = await httpClient.PostAsync(VerifyUri, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Cloudflare Siteverify returned HTTP {StatusCode}.", (int)response.StatusCode);
                return false;
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var result = await JsonSerializer.DeserializeAsync<TurnstileVerifyResponse>(
                responseStream,
                cancellationToken: cancellationToken);

            if (result?.Success == true)
                return true;

            logger.LogInformation("Turnstile verification was rejected. Error codes: {ErrorCodes}",
                result?.ErrorCodes is { Length: > 0 } codes ? string.Join(",", codes) : "none");
            return false;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not reach Cloudflare Siteverify.");
            return false;
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Cloudflare Siteverify returned an unreadable response.");
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Cloudflare Siteverify timed out.");
            return false;
        }
    }

    private sealed class TurnstileVerifyResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; init; }

        [JsonPropertyName("error-codes")]
        public string[]? ErrorCodes { get; init; }
    }
}
