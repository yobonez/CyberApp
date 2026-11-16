namespace CyberApp.Shared.DTO;

public class UserDto
{
    public string? Id { get; set; }
    public string? Username { get; set; }
    public string? Email { get; set; }
    public DateTimeOffset? LoginExpiration { get; set; }
}

