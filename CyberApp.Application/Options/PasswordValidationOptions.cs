using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>
/// Static (systems administrator) part of the password policy. The runtime-switchable parts
/// (sequence validator, password validity in days) live in the database, see SecuritySettings.
/// </summary>
public class PasswordValidationOptions
{
    public const string Password = "PasswordValidation";

    /// <summary>Variant 3: minimum length 15. Length matters, composition does not (NIST SP 800-63B).</summary>
    [Range(8, 64)]
    public int MinimumLength { get; set; } = 15;

    /// <summary>Longest accepted password (NIST asks for at least 64; the cap protects the Argon2 hasher from abuse).</summary>
    [Range(64, 1024)]
    public int MaximumLength { get; set; } = 128;

    /// <summary>How many previous passwords (hashes) are checked when a new password is chosen.</summary>
    [Range(1, 200)]
    public int HistoryDepth { get; set; } = 24;

    /// <summary>Context-specific words that may not appear in a password (service name, ...).</summary>
    public string[] ContextWords { get; set; } = ["cyberapp"];
}
