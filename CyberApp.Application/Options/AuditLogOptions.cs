using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>
/// Location of the CSV audit log. There is deliberately no "enabled" switch:
/// security event logging cannot be turned off (exercise 3, task 4).
/// </summary>
public sealed class AuditLogOptions
{
    public const string AuditLog = "AuditLog";

    [Required, MinLength(1)]
    public string FilePath { get; set; } = "logs.csv";

    /// <summary>Resolve reverse-DNS names for client IPs (cached, short timeout).</summary>
    public bool ResolveHostnames { get; set; } = true;
}
