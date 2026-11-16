namespace CyberApp.ApplicationService.DTO;

public class ForgotPasswordDto
{
    public required string CallbackUrl { get; set; }
    public required string Email { get; set; }
}