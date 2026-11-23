using CyberApp.Shared.Errors;

namespace CyberApp.API.Middleware;

/// <summary>
/// A user who signed in with a one-time password (or whose password expired) holds a restricted session: until a
/// new password is set, everything except changing the password, refreshing, reading the profile and signing out
/// is refused with 403 <c>auth.password_change_required</c>.
/// </summary>
public sealed class PasswordChangeEnforcementMiddleware(RequestDelegate next)
{
    public const string ItemKey = "session.must_change_password";

    private static readonly string[] AllowedPrefixes =
    [
        "/api/Auth/changePassword",
        "/api/Auth/logout",
        "/api/Auth/refresh",
        "/api/Auth/me",
        "/api/Static/" // the CAPTCHA challenge the change-password form needs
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
