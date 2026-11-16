using CyberApp.ApplicationService.Interfaces.Service;
using System.Net;
using System.Net.Sockets;

namespace CyberApp.API.Middleware;

public class LoginAuditMiddleware
{
    private readonly RequestDelegate _next;

    public LoginAuditMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public static string GetClientIpAddress(HttpContext context)
    {
        string? forwardedHeader = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();

        if (!string.IsNullOrEmpty(forwardedHeader))
        {
            return forwardedHeader.Split(',')[0].Trim();
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.Value != "/api/Auth") { await _next(context); return; }

        var clientAuditContext = context.RequestServices.GetRequiredService<IClientAuditContext>();
        var ip = GetClientIpAddress(context);

        AddressFamily addressFamily = IPAddress.Parse(ip).AddressFamily;

        string dnsEntry = "";
        try
        {
            dnsEntry = (await Dns.GetHostEntryAsync(ip, addressFamily)).HostName;
        }
        catch (SocketException)
        {
            dnsEntry = "";
        }

        if (addressFamily == AddressFamily.InterNetwork)
        {
            clientAuditContext.Ip = ip;
            clientAuditContext.Hostname = dnsEntry;
        }
        else if (addressFamily == AddressFamily.InterNetworkV6)
        {
            clientAuditContext.Ip = "";
            clientAuditContext.Hostname = dnsEntry == "" ? ip : dnsEntry;
        }


        await _next(context);
    }
}
