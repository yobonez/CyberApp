namespace CyberApp.API.Middleware;

/// <summary>Writes a problem-details response with a stable <c>code</c> from places that run outside MVC (auth events, middleware).</summary>
public static class ProblemResponses
{
    public static async Task WriteAsync(HttpContext context, int status, string code, string detail, string? title = null)
    {
        context.Response.StatusCode = status;

        var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = status,
            Title = title ?? Reason(status),
            Detail = detail,
            Instance = context.Request.Path
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = context.TraceIdentifier;

        var service = context.RequestServices.GetService<Microsoft.AspNetCore.Http.IProblemDetailsService>();
        if (service is null || !await service.TryWriteAsync(new Microsoft.AspNetCore.Http.ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = problem
            }))
        {
            await context.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
        }
    }

    private static string Reason(int status) => status switch
    {
        400 => "Bad request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        429 => "Too many requests",
        _ => "Error"
    };
}
