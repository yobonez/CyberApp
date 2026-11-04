namespace CyberApp.Shared.Requests;

public class LoginRequest
{
    //public required string TurnstileToken { get; set; } TODO: too early
    public required string Username { get; set; }
    public required string Password { get; set; }
}
