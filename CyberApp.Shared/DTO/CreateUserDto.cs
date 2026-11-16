namespace CyberApp.ApplicationService.DTO;

public class CreateUserDto
{
    public required string UserName { get; set; }
    public required string Email { get; set; }
    public string? TemporaryPassword { get; set; }
    public required string CallbackUrl { get; set; }
}