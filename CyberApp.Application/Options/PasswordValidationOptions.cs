using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

/// <summary>
/// Część statyczna opcji haseł. Za część bazodanową odpowiada encja SecuritySettings.
/// </summary>
public class PasswordValidationOptions
{
    public const string Password = "PasswordValidation";

    [Range(8, 64)]
    public int MinimumLength { get; set; } = 15;

    [Range(64, 1024)]
    public int MaximumLength { get; set; } = 128;

    [Range(1, 200)]
    public int HistoryDepth { get; set; } = 24;

    public string[] ContextWords { get; set; } = ["cyberapp"];
}