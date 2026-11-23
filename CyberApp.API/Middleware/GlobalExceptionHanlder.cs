using CyberApp.ApplicationService.Exceptions;
using CyberApp.Shared.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CyberApp.API.Middleware;

/// <summary>
/// Turns every exception into an RFC 9457 problem-details response with a stable <c>code</c>.
/// Messages of <see cref="AppException"/> are authored by us and safe to show; everything else becomes a generic
/// 500 and the real cause is only logged (with the trace id the client receives), so errors never reveal what
/// happened inside the backend.
/// </summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, code) = MapException(exception);

        if (statusCode >= 500)
            logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", httpContext.TraceIdentifier);
        else
            logger.LogInformation("Request rejected with {Status} {Code}. TraceId: {TraceId}", statusCode, code, httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Type = GetProblemType(statusCode),
            Instance = httpContext.Request.Path,
            Detail = GetSafeErrorMessage(exception, httpContext)
        };

        problemDetails.Extensions["code"] = code;
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;
        problemDetails.Extensions["timestamp"] = DateTime.UtcNow;

        if (exception is AppException appException)
        {
            foreach (var (key, value) in appException.Extensions)
                problemDetails.Extensions[key] = value;

            if (appException is TooManyRequestsException tooMany)
                httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(tooMany.RetryAfter.TotalSeconds)).ToString();
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }

    private static (int StatusCode, string Title, string Code) MapException(Exception exception) => exception switch
    {
        AppException appEx => ((int)appEx.StatusCode, Reason((int)appEx.StatusCode), appEx.ErrorCode),
        BadHttpRequestException => (StatusCodes.Status400BadRequest, "Bad request", ErrorCodes.BadRequest),
        ArgumentException => (StatusCodes.Status400BadRequest, "Bad request", ErrorCodes.BadRequest),
        KeyNotFoundException => (StatusCodes.Status404NotFound, "Not found", ErrorCodes.NotFound),
        UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized", ErrorCodes.Unauthenticated),
        _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred", ErrorCodes.Internal)
    };

    private static string Reason(int status) => status switch
    {
        400 => "Bad request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        422 => "Unprocessable entity",
        429 => "Too many requests",
        _ => "An unexpected error occurred"
    };

    private static string GetProblemType(int statusCode) => statusCode switch
    {
        400 => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
        401 => "https://tools.ietf.org/html/rfc9110#section-15.5.2",
        403 => "https://tools.ietf.org/html/rfc9110#section-15.5.4",
        404 => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
        409 => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
        422 => "https://tools.ietf.org/html/rfc9110#section-15.5.21",
        429 => "https://tools.ietf.org/html/rfc9110#section-15.5.30",
        _ => "https://tools.ietf.org/html/rfc9110#section-15.6.1"
    };

    private static string? GetSafeErrorMessage(Exception exception, HttpContext context)
    {
        if (exception is AppException)
            return exception.Message;

        // Client mistakes get a fixed sentence; internals are never echoed (not even exception messages) outside Development.
        var status = MapException(exception).StatusCode;
        if (status < 500)
            return status == StatusCodes.Status404NotFound ? "The requested resource was not found." : "The request could not be processed.";

        var env = context.RequestServices.GetRequiredService<IHostEnvironment>();
        return env.IsDevelopment() ? exception.Message : "The server could not complete the request. Quote the trace id when reporting this.";
    }
}
