namespace CyberApp.ApplicationService.Interfaces.Service;

public interface ITokenRevocationService
{
    void RevokeSession(string sid, DateTime expiresAtUtc);
    bool IsSessionRevoked(string sid);
}