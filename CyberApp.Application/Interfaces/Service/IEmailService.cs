namespace CyberApp.Application.Interfaces.Service;

public interface IEmailService
{
    public void SendEmail(string toEmail, string subject, string content);
}
