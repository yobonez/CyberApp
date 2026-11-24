using CyberApp.Shared.Errors;

namespace CyberApp.API.Middleware;

public sealed class PasswordChangeEnforcementMiddleware(RequestDelegate next)
{
    public const string ItemKey = "session.must_change_password";

    private static readonly string[] AllowedPrefixes =
    [
        "/api/Auth/changePassword",
        "/api/Auth/logout",
        "/api/Auth/refresh",
        "/api/Auth/me",
        "/api/Static/" // the turnstile challenge the change-password form needs
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            context.Items.TryGetValue(ItemKey, out var flag) && flag is true &&
            !AllowedPrefixes.Any(p => context.Request.Path.StartsWithSegments(p.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)))
        {
            await ProblemResponses.WriteAsync(context, StatusCodes.Status403Forbidden, ErrorCodes.PasswordChangeRequired,
                "You must set your own password before you can use the application.");
            return;
        }

        await next(context);
    }
}