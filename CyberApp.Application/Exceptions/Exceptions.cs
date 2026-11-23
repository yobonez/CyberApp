using System.Net;
using CyberApp.Shared.Errors;

namespace CyberApp.ApplicationService.Exceptions
{
    public class AlreadyExistsException(string message, string errorCode = ErrorCodes.Conflict)
        : AppException(message, HttpStatusCode.Conflict, errorCode);

    public class BadRequestException(string message, string errorCode = ErrorCodes.BadRequest)
        : AppException(message, HttpStatusCode.BadRequest, errorCode);

    public class ForbiddenException(string message, string errorCode = ErrorCodes.Forbidden)
        : AppException(message, HttpStatusCode.Forbidden, errorCode);

    public class NotFoundException(string message, string errorCode = ErrorCodes.NotFound)
        : AppException(message, HttpStatusCode.NotFound, errorCode);

    public class UnauthorizedException(string message, string errorCode = ErrorCodes.Unauthenticated)
        : AppException(message, HttpStatusCode.Unauthorized, errorCode);

    public class UnprocessableEntityException(string message, string errorCode = ErrorCodes.Validation)
        : AppException(message, HttpStatusCode.UnprocessableEntity, errorCode);

    public class WrongArgumentException(string message, string errorCode = ErrorCodes.BadRequest)
        : AppException(message, HttpStatusCode.BadRequest, errorCode);

    /// <summary>Operation refused by a business rule (e.g. deleting the last administrator).</summary>
    public class OperationNotAllowedException(string message)
        : AppException(message, HttpStatusCode.Conflict, ErrorCodes.OperationNotAllowed);

    /// <summary>Too many attempts: account lockout or per-IP limit. Carries the remaining wait.</summary>
    public class TooManyRequestsException : AppException
    {
        public TimeSpan RetryAfter { get; }

        public TooManyRequestsException(string message, TimeSpan retryAfter, string errorCode = ErrorCodes.TooManyRequests)
            : base(message, HttpStatusCode.TooManyRequests, errorCode)
        {
            RetryAfter = retryAfter;
            Extensions["retryAfterSeconds"] = (int)Math.Ceiling(Math.Max(0, retryAfter.TotalSeconds));
        }
    }

    public sealed class ValidationException : AppException
    {
        public IDictionary<string, string[]> Errors { get; }

        public ValidationException(IDictionary<string, string[]> errors, string errorCode = ErrorCodes.Validation)
            : base("One or more validation errors occurred.", HttpStatusCode.BadRequest, errorCode)
        {
            Errors = errors;
            Extensions["errors"] = errors;
        }

        public ValidationException(string field, string error, string errorCode = ErrorCodes.Validation)
            : this(new Dictionary<string, string[]> { { field, [error] } }, errorCode)
        {
        }
    }
}
