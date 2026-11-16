using CyberApp.ApplicationService.Interfaces.Service;

namespace CyberApp.ApplicationService.Services;

public class ClientAuditContext : IClientAuditContext
{
    public required string Ip { get; set; }
    public required string Hostname { get; set; }
}
