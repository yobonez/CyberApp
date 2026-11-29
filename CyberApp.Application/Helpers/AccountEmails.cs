using System.Net;
using CyberApp.ApplicationService.Interfaces.Service;

namespace CyberApp.ApplicationService.Helpers;

/// <summary>Zbiór emaili do wysłania w razie wystąpienia różnych zdarzeń na danym koncie</summary>
public static class AccountEmails
{
    public static void SendTemporaryPassword(IEmailService email, string toEmail, string userName, string password, int validityHours)
    {
        email.SendEmail(toEmail, "CyberApp - one-time password",
            $"""
             <h1>CyberApp</h1>
             <p>Hello {WebUtility.HtmlEncode(userName)}, an administrator issued a one-time password for your account:</p>
             <p><u>{WebUtility.HtmlEncode(password)}</u></p>
             <p>It can be used to sign in <b>once</b> and is valid for {validityHours} hours. After signing in you must choose your own password.</p>
             <p>If you didn't expect this message, please ignore it and contact an administrator.</p>
             """, real: true);
    }

    public static void SendEmailVerification(IEmailService email, string toEmail, string callback)
    {
        email.SendEmail(toEmail, "CyberApp - Email verification",
            $"""
             <h1>CyberApp</h1>
             <p>Here's your verification link: <a href='{WebUtility.HtmlEncode(callback)}'>click here</a>.</p>
             <p>If you didn't request this, please ignore this email.</p>
             """, real: true);
    }

    public static void SendPasswordReset(IEmailService email, string toEmail, string callback)
    {
        email.SendEmail(toEmail, "CyberApp - Password reset has been requested",
            $"""
             <h1>CyberApp</h1>
             <p>Here's your password reset link: <a href='{WebUtility.HtmlEncode(callback)}'>click here</a>.</p>
             <p>If you didn't request this, please ignore this email.</p>
             """, real: true);
    }
}