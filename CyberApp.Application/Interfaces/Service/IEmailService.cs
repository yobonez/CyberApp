namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IEmailService
{
    public void SendEmail(string toEmail, string subject, string content, bool real = false);
}
