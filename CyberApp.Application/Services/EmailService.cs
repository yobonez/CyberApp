using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace CyberApp.ApplicationService.Services;

internal class EmailService(IOptions<SmtpOptions> options, ILogger<EmailService> logger) : IEmailService
{
    public void SendEmail(string toEmail, string subject, string content, bool real = false)
    {
        var fakeMessage = $"""
            ================================================
            




            Subject: {subject}
            To: {toEmail}

            Content: {content}
            



            ================================================
            """;


        logger.Log(LogLevel.Information, fakeMessage);

        if (!real) return;

        var o = options.Value;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(o.FromName, o.FromAddress));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = content }.ToMessageBody();

        try
        {
            using var client = new SmtpClient();
            client.Connect(o.Host, o.Port, SecureSocketOptions.StartTls);
            client.Authenticate(o.UserName, o.Password);
            client.Send(message);
            client.Disconnect(true);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Sending e-mail '{Subject}' failed.", subject);
        }
    }
}
