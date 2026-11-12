using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace CyberApp.ApplicationService.Services;

public class TurnstileService(HttpClient httpClient, IOptions<TurnstileOptions> options) : ITurnstileService
{
    public async Task<bool> VerifyTokenAsync(string token)
    {
        var response = await httpClient.PostAsync(
            "https://challenges.cloudflare.com/turnstile/v0/siteverify",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "secret", options.Value.SecretKey! },
                { "response", token }
            })
        );

        if (!response.IsSuccessStatusCode)
            return false;

        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<TurnstileResponse>(json);

        return result?.success == true;
    }
}

public class TurnstileResponse
{
    public bool success { get; set; }
    public string[] errorCodes { get; set; }
}