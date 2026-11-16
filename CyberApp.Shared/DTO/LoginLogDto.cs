using CyberApp.Shared.Enums;

namespace CyberApp.Shared.DTO;

public class LoginLogDto
{
    public DateOnly Date { get; set; }
    public TimeOnly Time { get; set; }
    public required string Ip { get; set; }
    public required string Host { get; set; }
    public LoginAttempt AttemptResult { get; set; }
    public required string Username { get; set; }
}
