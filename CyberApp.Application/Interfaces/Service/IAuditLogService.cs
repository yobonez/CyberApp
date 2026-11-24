using CyberApp.ApplicationService.Audit;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IAuditLogService
{
    Task LogAsync(string action, AuditResult result, string description, string? user = null);

    Task<AuditLogPageDto> QueryAsync(AuditLogFilter filter, int page, int pageSize);

    Task<AuditExport> ExportAsync(AuditLogFilter filter);

    Task<AuditVerificationDto> VerifyAsync();
}