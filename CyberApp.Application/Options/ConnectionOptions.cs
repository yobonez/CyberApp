using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public class ConnectionOptions
{
    [Required]
    public required string DbVersion { get; set; }
    [Required]
    public required string DbCredentials { get; set; }
    [Required]
    public required string Pepper { get; set; }
}
