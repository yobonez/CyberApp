namespace CyberApp.ApplicationService.Options;

/// <summary>
/// Base URL used in links that are e-mailed to users (verification, password reset). Set it in production:
/// otherwise the link is built from the request's Host header, which an attacker can forge (reset-link poisoning).
/// </summary>
public sealed class PublicUrlOptions
{
    public const string PublicUrl = "PublicUrl";

    /// <summary>For example <c>https://cyberapp.example.com</c>. Optional.</summary>
    public string? BaseUrl { get; set; }
}
