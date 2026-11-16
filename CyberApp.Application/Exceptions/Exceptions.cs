using System.Net;

namespace CyberApp.ApplicationService.Exceptions
{
    public class AlreadyExistsException : AppException
    {
        public AlreadyExistsException(string message) : base(message)
        {
        }
    }
    public class BadRequestException : AppException
    {
        public BadRequestException(string message) : base(message)
        {
        }
    }

    public class ForbiddenException : AppException
    {
        public ForbiddenException(string message) : base(message)
        {
        }
    }

    public class NotFoundException : AppException
    {
        public NotFoundException(string message) : base(message)
        {
        }
    }

    public class TooManyRequestsException : AppException
    {
        public TooManyRequestsException(string message) : base(message)
        {
        }
    }

    public class UnauthorizedException : AppException
    {
        public UnauthorizedException(string message) : base(message)
        {
        }
    }

    public class UnprocessableEntityException : AppException
    {
        public UnprocessableEntityException(string message) : base(message)
        {
        }
    }

    public class WrongArgumentException : AppException
    {
        public WrongArgumentException(string message) : base(message)
        {
        }
    }

    public sealed class ValidationException : AppException
    {
        public IDictionary<string, string[]> Errors { get; }

        public ValidationException(IDictionary<string, string[]> errors)
            : base("One or more validation errors occurred.", HttpStatusCode.BadRequest)
        {
            Errors = errors;
        }

        public ValidationException(string field, string error)
            : base("One or more validation errors occurred.", HttpStatusCode.BadRequest)
        {
            Errors = new Dictionary<string, string[]>
        {
            { field, [error] }
        };
        }
    }
}
