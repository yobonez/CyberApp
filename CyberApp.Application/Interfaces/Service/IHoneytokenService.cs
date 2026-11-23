using CyberApp.Domain.Entities;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IHoneytokenService
{
    /// <summary>Someone tried to log in to the trap account. Always an incident.</summary>
    Task OnAccountUsedAsync(string userName, string? ip);

    /// <summary>Someone opened the trap article. Always an incident.</summary>
    Task OnArticleAccessedAsync(Article article);

    /// <summary>Webhook call from canarytokens.org. Returns false when the secret is wrong or the endpoint is disabled.</summary>
    Task<bool> HandleCanaryWebhookAsync(string secret, string payload);

    /// <summary>Creates the trap account and trap article (idempotent) and "leaks" the credentials by e-mail.</summary>
    Task PlantAsync();
}
