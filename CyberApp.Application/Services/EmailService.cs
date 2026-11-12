using CyberApp.ApplicationService.Interfaces.Service;

namespace CyberApp.ApplicationService.Services;

internal class EmailService : IEmailService
{
    public void SendEmail(string toEmail, string subject, string content)
    {
        var message = $"""
            Subject: {subject}
            To: {toEmail}

            Content: {content}
            """;


        Console.WriteLine(message);
    }
}
