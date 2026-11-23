using CyberApp.ApplicationService.Audit;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

/// <summary>
/// Append-only CSV audit log with a SHA-1 column on every row. Implemented as a singleton that owns the file.
/// There is intentionally no update / delete / disable operation.
/// </summary>
public interface IAuditLogStore
{
    Task<AuditLogEntryDto> AppendAsync(AuditRecord record);
    Task<AuditLogPageDto> QueryAsync(AuditLogFilter filter, int page, int pageSize);
    Task<(byte[] Content, int Rows)> ExportAsync(AuditLogFilter filter);
    Task<AuditVerificationDto> VerifyAsync();
}
