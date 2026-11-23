using CyberApp.ApplicationService.Audit;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IAuditLogService
{
    /// <summary>Writes one row. User/IP default to the current request's context. Never throws.</summary>
    Task LogAsync(string action, AuditResult result, string description, string? user = null);

    Task<AuditLogPageDto> QueryAsync(AuditLogFilter filter, int page, int pageSize);

    /// <summary>Exports the (filtered) log; the export itself is logged.</summary>
    Task<AuditExport> ExportAsync(AuditLogFilter filter);

    /// <summary>Recomputes every row's SHA-1 and checks the sequence; the run itself is logged.</summary>
    Task<AuditVerificationDto> VerifyAsync();
}
