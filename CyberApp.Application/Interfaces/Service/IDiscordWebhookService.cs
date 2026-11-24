using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IDiscordWebhookService
{
    // logowanie alertów webhookiem
    Task SendAsync(AlertDto alert);
}