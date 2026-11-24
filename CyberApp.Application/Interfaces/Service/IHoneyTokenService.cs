using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IHoneytokenService
{
    Task OnAccountUsedAsync(string userName, string? ip);

    Task OnArticleAccessedAsync(Article article);

    Task<bool> HandleCanaryWebhookAsync(string secret, string payload);

    Task PlantAsync();
}