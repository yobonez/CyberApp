using System.ComponentModel.DataAnnotations;

namespace CyberApp.ApplicationService.Options;

public class JwtOptions
{
    public const string Jwt = "Jwt";


    [Required]
    public string? Issuer { get; set; }
    [Required]
    public string? Audience { get; set; }
    [Required]
    [Range(1, 15, ErrorMessage = "Sesje dla pojedynczego tokenu nie powinny być długie.")]
    public int ExpirationInMinutes { get; set; }
    [Required]
    [MinLength(64, ErrorMessage = "Podany klucz do hmac SHA512 jest za krótkai")]
    public string? SecretKey { get; set; }
}