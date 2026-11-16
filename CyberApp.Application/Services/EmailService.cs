using CyberApp.ApplicationService.Interfaces.Service;
using Microsoft.Extensions.Logging;

namespace CyberApp.ApplicationService.Services;

internal class EmailService(ILogger<EmailService> logger) : IEmailService
{
    public void SendEmail(string toEmail, string subject, string content)
    {
        var message = $"""
            ================================================
            




            Subject: {subject}
            To: {toEmail}

            Content: {content}
            



            ================================================
            """;


        logger.Log(LogLevel.Information, message);
    }
}
