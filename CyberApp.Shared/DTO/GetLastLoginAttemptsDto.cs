namespace CyberApp.Shared.DTO;

public class GetLastLoginAttemptsDto
{
    public required string Username { get; set; }
    public int FromIndex { get; set; }
    public int Amount { get; set; }
}
