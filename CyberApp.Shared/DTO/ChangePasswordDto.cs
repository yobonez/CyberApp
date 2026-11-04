namespace CyberApp.Shared.DTO;

public class ChangePasswordDto
{
    public required int UserId { get; set; }
    public required string OldPassword { get; set; }
    public required string NewPassword { get; set; }
}
