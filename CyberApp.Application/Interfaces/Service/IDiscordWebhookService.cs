using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IDiscordWebhookService
{
    /// <summary>Best effort: failures are logged, never thrown.</summary>
    Task SendAsync(AlertDto alert);
}
