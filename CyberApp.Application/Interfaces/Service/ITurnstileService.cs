namespace CyberApp.Application.Interfaces.Service;

public interface ITurnstileService
{
    Task<bool> VerifyTokenAsync(string token);
}
