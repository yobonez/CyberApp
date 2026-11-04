namespace CyberApp.Shared.Requests;

public class ForgotPasswordRequest
{
    //public required string TurnstileToken { get; set; } TODO: too early
    public required string Email { get; set; }
}
