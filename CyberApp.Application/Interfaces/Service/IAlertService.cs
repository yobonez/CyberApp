using CyberApp.Domain.Entities;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IAlertService
{
    // alert, log, webhook
    Task RaiseAsync(AlertType type, AlertSeverity severity, string message, string? userName, string? ip);

    // na ilość nieudanych z wariantu
    Task EvaluateFailedLoginAsync(string loginKey, string? ip);

    // na złamanie zasady logowania od 22 do 6
    Task EvaluateSuccessfulLoginAsync(string userName, string? ip);

    Task<List<AlertDto>> GetAlertsAsync(bool onlyUnacknowledged, int take);
    Task AcknowledgeAsync(int id, string actor);
}