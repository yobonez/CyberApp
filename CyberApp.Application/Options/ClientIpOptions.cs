namespace CyberApp.ApplicationService.Options;

/// <summary>How the client's IP address is determined for auditing and rate limiting.</summary>
public sealed class ClientIpOptions
{
    public const string ClientIp = "ClientIp";

    /// <summary>
    /// Honour <c>X-Forwarded-For</c>. Enable ONLY behind a reverse proxy you control (and that overwrites the header),
    /// otherwise any client can spoof its address and evade the IP limit or poison the audit log.
    /// </summary>
    public bool TrustForwardedHeaders { get; set; }
}
