namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IClientAuditContext
{
    string Ip { get; set; }
    string Hostname { get; set; }
    string? UserName { get; set; }
    string? UserId { get; set; }
    string? SessionId { get; set; }
}