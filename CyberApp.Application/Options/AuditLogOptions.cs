using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public sealed class AuditLogOptions
{
    public const string AuditLog = "AuditLog";

    [Required, MinLength(1)]
    public string FilePath { get; set; } = "logs.csv";

    public bool ResolveHostnames { get; set; } = true;
}