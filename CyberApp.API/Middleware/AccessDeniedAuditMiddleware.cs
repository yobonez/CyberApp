using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Interfaces.Service;
using Microsoft.AspNetCore.Authorization;

namespace CyberApp.API.Middleware;

/// <summary>
/// Writes an audit row for every access denial: 403 on any endpoint, and 401 on endpoints that require authentication.
/// (Failed logins and CAPTCHA failures have their own, more specific, audit rows.)
/// </summary>
public sealed class AccessDeniedAuditMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAuditLogService audit)
    {
        await next(context);

        var status = context.Response.StatusCode;
        if (status is not (StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden))
            return;

        var protectedEndpoint = context.GetEndpoint()?.Metadata.GetMetadata<IAuthorizeData>() is not null;
        if (status == StatusCodes.Status401Unauthorized && !protectedEndpoint)
            return;

        await audit.LogAsync(AuditActions.AccessDenied, AuditResult.Denied,
            $"HTTP {status} for {context.Request.Method} {context.Request.Path}.");
    }
}
