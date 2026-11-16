using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public class PasswordValidationOptions
{
    public const string Password = "PasswordValidation";

    [Required]
    public required string BlockKeyboardSequences { get; set; }
}
