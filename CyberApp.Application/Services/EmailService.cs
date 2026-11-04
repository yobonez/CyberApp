using CyberApp.Application.Interfaces.Service;

namespace CyberApp.Application.Services;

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
