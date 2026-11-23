using System.Net;
using CyberApp.Shared.Errors;

namespace CyberApp.ApplicationService.Exceptions
{
    /// <summary>
    /// Base class for errors whose message is written by us and is therefore safe to show to the client.
    /// The global exception handler turns these into problem-details responses carrying a stable
    /// <see cref="ErrorCode"/>. Anything that is not an <see cref="AppException"/> is reported as a
    /// generic 500 and only logged server-side.
    /// </summary>
    public abstract class AppException : Exception
    {
        public HttpStatusCode StatusCode { get; }

        /// <summary>Stable machine-readable code, see <see cref="ErrorCodes"/>.</summary>
        public string ErrorCode { get; }

        /// <summary>Extra members of the problem-details response (e.g. <c>retryAfterSeconds</c>).</summary>
        public IDictionary<string, object?> Extensions { get; } = new Dictionary<string, object?>();

        protected AppException(
            string message,
            HttpStatusCode statusCode = HttpStatusCode.InternalServerError,
            string errorCode = ErrorCodes.Internal)
            : base(message)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
        }
    }
}
