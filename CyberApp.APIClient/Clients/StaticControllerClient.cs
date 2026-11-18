using System.Text.RegularExpressions;

namespace CyberApp.APIClient.Clients;

/// <summary>
/// Fetches both challenge assets from the API. The script is inlined into the
/// document before it is assigned to a WebView so the WebView only needs to
/// contact Cloudflare, not the API's local-development TLS endpoint.
/// </summary>
public sealed class StaticControllerClient(HttpClient httpClient, ITokenStore tokenStore)
    : BaseClient(httpClient, tokenStore)
{
    private static readonly Regex ScriptTag = new(
        "<script\\s+src=\"/api/Static/turnstile-script[^\"]*\"\\s+nonce=\"(?<nonce>[^\"]+)\"\\s*>\\s*</script>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public async Task<string> GetTurnstileChallengeAsync(CancellationToken cancellationToken = default)
    {
        var html = await GetTextAsync("api/Static/turnstile", cancellationToken);
        var script = await GetTextAsync("api/Static/turnstile-script?v=1", cancellationToken);

        var replaced = ScriptTag.Replace(html, match =>
        {
            var nonce = match.Groups["nonce"].Value;
            return $"<script nonce=\"{nonce}\">\n{script}\n</script>";
        }, 1);

        if (ReferenceEquals(replaced, html) || replaced == html)
            throw new InvalidOperationException("The API challenge page did not contain the expected Turnstile script element.");

        return replaced;
    }
}
