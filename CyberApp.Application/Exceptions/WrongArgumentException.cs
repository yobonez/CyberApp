namespace CyberApp.ApplicationService.Exceptions;

public class WrongArgumentException : Exception
{
    public WrongArgumentException(string message) : base(message)
    {
    }
}