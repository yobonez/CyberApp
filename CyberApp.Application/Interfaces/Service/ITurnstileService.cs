namespace CyberApp.ApplicationService.Interfaces.Service;

public interface ITurnstileService
{
    Task<bool> VerifyTokenAsync(string token, CancellationToken cancellationToken = default);
}
