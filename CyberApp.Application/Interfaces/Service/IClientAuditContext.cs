namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IClientAuditContext
{
    public string Ip { get; set; }
    public string Hostname { get; set; }
}
