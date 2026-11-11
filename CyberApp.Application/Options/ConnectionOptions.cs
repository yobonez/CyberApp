using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public class ConnectionOptions
{
    public const string Connection = "Connection";

    [Required]
    public required string DbVersion { get; set; }
    [Required]
    public required string DbCredentials { get; set; }
    [Required]
    public required string Pepper { get; set; }
}
