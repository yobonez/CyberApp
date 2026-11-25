using CyberApp.ApplicationService.Audit;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

/// <summary>
/// Zarządzanie csv z logami tylko do dopisywania, bez usuwania i edycji.
/// Wpisy weryfikowane za pomocą sha1 (źle)
/// </summary>
public interface IAuditLogStore
{
    Task<AuditLogEntryDto> AppendAsync(AuditRecord record);
    Task<AuditLogPageDto> QueryAsync(AuditLogFilter filter, int page, int pageSize);
    Task<(byte[] Content, int Rows)> ExportAsync(AuditLogFilter filter);
    Task<AuditVerificationDto> VerifyAsync();
}