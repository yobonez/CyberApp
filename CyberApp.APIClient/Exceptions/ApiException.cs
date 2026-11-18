namespace CyberApp.APIClient.Exceptions;

public class ApiException : Exception
{
    public ProblemDetails? ProblemDetails { get; }

    public ApiException(string message, ProblemDetails? problemDetails)
        : base(message)
    {
        ProblemDetails = problemDetails;
    }
}
