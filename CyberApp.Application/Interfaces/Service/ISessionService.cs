using CyberApp.ApplicationService.Models;
using CyberApp.Domain.Entities.Identity;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface ISessionService
{
    Task<IssuedTokens> CreateAsync(ApplicationUser user, IList<string> roles, bool mustChangePassword, string? ip);

    /// <summary>Rotates the refresh token. Throws <c>UnauthorizedException(auth.session_expired)</c> if the session is gone, inactive or the token was reused.</summary>
    Task<RefreshOutcome> RefreshAsync(string refreshToken, string? ip);

    /// <summary>Called for every authenticated request: checks revocation / absolute lifetime / inactivity and records activity.</summary>
    Task<SessionValidation> ValidateAndTouchAsync(string sessionId);

    Task RevokeAsync(string sessionId, string reason);
    Task RevokeAllForUserAsync(string userId, string reason);
}
