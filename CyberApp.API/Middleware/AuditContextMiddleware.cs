using System.Net;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using Microsoft.Extensions.Options;

namespace CyberApp.API.Middleware;

public sealed class AuditContextMiddleware(RequestDelegate next, IOptions<ClientIpOptions> options)
{
    public static string ResolveClientIp(HttpContext context, ClientIpOptions options)
    {
        if (options.TrustForwardedHeaders)
        {
            // Only honoured behind a trusted reverse proxy that overwrites the header; otherwise it is client-controlled.
            var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            var first = forwarded?.Split(',')[0].Trim();
            if (!string.IsNullOrEmpty(first) && IPAddress.TryParse(first, out var parsed))
                return Normalise(parsed);
        }

        var remote = context.Connection.RemoteIpAddress;
        return remote is null ? "unknown" : Normalise(remote);
    }

    public async Task InvokeAsync(HttpContext context, IClientAuditContext client)
    {
        client.Ip = ResolveClientIp(context, options.Value);
        await next(context);
    }

    private static string Normalise(IPAddress address) =>
        (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
}