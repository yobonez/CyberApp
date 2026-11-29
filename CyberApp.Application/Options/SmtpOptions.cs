using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public sealed class SmtpOptions
{
    public const string Smtp = "Smtp";

    [Required] public string Host { get; set; } = "smtp.gmail.com";
    [Range(1, 65535)] public int Port { get; set; } = 587;
    [Required, EmailAddress] public string UserName { get; set; } = "";
    [Required] public string Password { get; set; } = "";
    [Required, EmailAddress] public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "CyberApp";
}