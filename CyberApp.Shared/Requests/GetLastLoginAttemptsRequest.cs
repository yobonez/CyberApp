namespace CyberApp.Shared.Requests;

public class GetLastLoginAttemptsRequest
{
    public int FromIndex { get; set; }
    public int Amount { get; set; }
}
