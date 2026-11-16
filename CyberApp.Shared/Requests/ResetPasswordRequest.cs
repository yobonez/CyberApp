namespace CyberApp.Shared.Requests;

// TODO: probably will need changing according to rules
public class ResetPasswordRequest
{
    //public required string TurnstileToken { get; set; } TODO: too early
    public required string Email { get; set; }
    public required string ResetCode { get; set; }
    public required string NewPassword { get; set; }
}
