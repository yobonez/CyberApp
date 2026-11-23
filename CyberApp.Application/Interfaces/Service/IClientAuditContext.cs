namespace CyberApp.ApplicationService.Interfaces.Service;

/// <summary>Per-request facts (who, from where) that every audit row needs. Filled by the audit-context middleware.</summary>
public interface IClientAuditContext
{
    string Ip { get; set; }
    string Hostname { get; set; }
    string? UserName { get; set; }
    string? UserId { get; set; }
    string? SessionId { get; set; }
}
