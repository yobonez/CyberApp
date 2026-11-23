using CyberApp.ApplicationService.Interfaces.Service;

namespace CyberApp.ApplicationService.Services;

public class ClientAuditContext : IClientAuditContext
{
    public string Ip { get; set; } = "unknown";
    public string Hostname { get; set; } = "";
    public string? UserName { get; set; }
    public string? UserId { get; set; }
    public string? SessionId { get; set; }
}
