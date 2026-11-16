namespace CyberApp.Shared.DTO;

public class ChangePasswordDto
{
    public required string Email { get; set; }
    public required string OldPassword { get; set; }
    public required string NewPassword { get; set; }
}
