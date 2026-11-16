namespace CyberApp.Shared.Requests;

public class SignUpRequest
{
    public string Email { get; set; }
    public string Username { get; set; }
    public string Password { get; set; }

    //public required string TurnstileToken { get; init; }
}
