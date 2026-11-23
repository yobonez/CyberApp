using CyberApp.Domain.Entities;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IAlertService
{
    /// <summary>Stores the alert (admin panel), writes it to the audit log and forwards it to the webhook.</summary>
    Task RaiseAsync(AlertType type, AlertSeverity severity, string message, string? userName, string? ip);

    /// <summary>Rule: at least N failed logins on one account within M minutes.</summary>
    Task EvaluateFailedLoginAsync(string loginKey, string? ip);

    /// <summary>Rule (variant 3): successful login between 22:00 and 06:00.</summary>
    Task EvaluateSuccessfulLoginAsync(string userName, string? ip);

    Task<List<AlertDto>> GetAlertsAsync(bool onlyUnacknowledged, int take);
    Task AcknowledgeAsync(int id, string actor);
}
