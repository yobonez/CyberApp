namespace CyberApp.Shared.Requests;

// TODO: probably will need changing according to rules
public class ResetPasswordRequest
{
    //public required string TurnstileToken { get; set; } TODO: too early
    public required string Token { get; set; }
    public required string NewPassword { get; set; }
}
