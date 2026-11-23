using System.Net;

namespace CyberApp.APIClient;

/// <summary>An error answered by the API: HTTP status, stable error code, readable message, optional lockout wait.</summary>
public sealed class ApiException(
    HttpStatusCode statusCode,
    string message,
    string? responseBody = null,
    string? code = null,
    int? retryAfterSeconds = null) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? ResponseBody { get; } = responseBody;

    /// <summary>Stable code such as <c>auth.locked</c> (see CyberApp.Shared.Errors.ErrorCodes).</summary>
    public string? Code { get; } = code;

    /// <summary>Seconds until a locked account / blocked IP may try again.</summary>
    public int? RetryAfterSeconds { get; } = retryAfterSeconds;
}
