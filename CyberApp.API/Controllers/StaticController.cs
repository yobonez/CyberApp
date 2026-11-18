using CyberApp.ApplicationService.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace CyberApp.API.Controllers;

/// <summary>
/// Hosts the small Turnstile challenge document and its configuration-aware script.
/// Serving these through the API keeps the public site key and the actual widget
/// initialization in one place while the private secret remains server-side.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public sealed class StaticController(IOptions<TurnstileOptions> turnstileOptions) : ControllerBase
{
    [HttpGet("turnstile")]
    [Produces("text/html")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult TurnstileChallenge()
    {
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18));
        var html = ReadChallengeTemplate().Replace("{{NONCE}}", HtmlEncoder.Default.Encode(nonce), StringComparison.Ordinal);

        Response.Headers["Content-Security-Policy"] =
            $"default-src 'none'; " +
            $"script-src 'self' https://challenges.cloudflare.com 'nonce-{nonce}'; " +
            "frame-src 'self' https://challenges.cloudflare.com; " +
            "connect-src 'self' https://challenges.cloudflare.com; " +
            "img-src 'self' data: https://challenges.cloudflare.com; " +
            "style-src 'self' 'unsafe-inline'; " +
            "base-uri 'none'; form-action 'none'";
        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return Content(html, "text/html; charset=utf-8", Encoding.UTF8);
    }

    [HttpGet("turnstile-script")]
    [Produces("application/javascript")]
    public ContentResult TurnstileScript()
    {
        // JSON serialization makes the configured key a safe JavaScript string literal.
        var siteKey = JsonSerializer.Serialize(turnstileOptions.Value.SiteKey);
        var script = $$"""
            (() => {
                const siteKey = {{siteKey}};
                const nonce = document.querySelector('meta[name="csp-nonce"]')?.content;
                const status = document.getElementById('turnstile-status');

                window.loadTurnstile = function () {
                    const renderWidget = function () {
                        if (!window.turnstile) {
                            if (status) status.textContent = 'Security verification is unavailable. Please retry.';
                            return;
                        }

                        window.turnstile.render('#turnstile-container', {
                            sitekey: siteKey,
                            callback: function (token) {
                                if (status) status.textContent = 'Verification complete.';
                                // The native MAUI WebView intercepts this scheme and captures the token.
                                window.location.href = 'cyberapp://turnstile?token=' + encodeURIComponent(token);
                            },
                            'expired-callback': function () {
                                if (status) status.textContent = 'The challenge expired. Complete it again.';
                            },
                            'error-callback': function () {
                                if (status) status.textContent = 'The challenge could not be loaded. Please retry.';
                            }
                        });
                    };

                    if (window.turnstile) {
                        renderWidget();
                        return;
                    }

                    const cloudflareScript = document.createElement('script');
                    cloudflareScript.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';
                    cloudflareScript.async = true;
                    cloudflareScript.defer = true;
                    if (nonce) cloudflareScript.nonce = nonce;
                    cloudflareScript.onload = renderWidget;
                    cloudflareScript.onerror = function () {
                        if (status) status.textContent = 'Could not connect to the security check.';
                    };
                    document.head.appendChild(cloudflareScript);
                };
            })();
            """;

        return Content(script, "application/javascript; charset=utf-8");
    }

    private static string ReadChallengeTemplate()
    {
        const string resourceName = "CyberApp.API.Static.turnstile.html";
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded challenge template '{resourceName}' was not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
