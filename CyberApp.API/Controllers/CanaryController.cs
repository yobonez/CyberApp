using CyberApp.ApplicationService.Interfaces.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberApp.API.Controllers;

/// <summary>
/// Receiver for canarytokens.org webhook notifications (set the token's webhook URL to
/// <c>https://your-host/api/Canary/{Honeytokens:WebhookSecret}</c>). Any accepted call is an incident.
/// Wrong or missing secret = plain 404, so the endpoint does not advertise itself.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class CanaryController(IHoneytokenService honeytokens) : ControllerBase
{
    private const int MaxBodyChars = 8192;

    [HttpPost("{secret}")]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> Receive(string secret)
    {
        using var reader = new StreamReader(Request.Body);
        var buffer = new char[MaxBodyChars];
        var read = await reader.ReadBlockAsync(buffer, 0, buffer.Length);
        var payload = new string(buffer, 0, read);

        return await honeytokens.HandleCanaryWebhookAsync(secret, payload) ? Ok() : NotFound();
    }
}
