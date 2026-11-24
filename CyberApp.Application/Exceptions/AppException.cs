using System.Net;
using CyberApp.Shared.Errors;

namespace CyberApp.ApplicationService.Exceptions
{
    public abstract class AppException : Exception
    {
        public HttpStatusCode StatusCode { get; }

        public string ErrorCode { get; }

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