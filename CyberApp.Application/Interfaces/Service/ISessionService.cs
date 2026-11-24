using CyberApp.ApplicationService.Models;
using CyberApp.Domain.Entities.Identity;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface ISessionService
{
    Task<IssuedTokens> CreateAsync(ApplicationUser user, IList<string> roles, bool mustChangePassword, string? ip);

    /// <summary>Rotacja tokenu odświeżania. Wyjątek <c>UnauthorizedException(auth.session_expired)</c> jeżeli nie ma określonej sesji, jest nieaktywna albo token został ponownie użyty (incydent)</summary>
    Task<RefreshOutcome> RefreshAsync(string refreshToken, string? ip);

    /// <summary>Przy każdym requeście sprawdza czy token odświeżania unieważniony / przedawniony / czy użytkownik jest nieaktywny.</summary>
    Task<SessionValidation> ValidateAndTouchAsync(string sessionId);

    Task RevokeAsync(string sessionId, string reason);
    Task RevokeAllForUserAsync(string userId, string reason);
}