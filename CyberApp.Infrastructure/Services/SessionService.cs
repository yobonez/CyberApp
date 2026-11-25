using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Models;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Infrastructure.Persistence;
using CyberApp.Shared.Claims;
using CyberApp.Shared.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CyberApp.Infrastructure.Services;

/// <summary>
/// Sesje po stronie serwera. Krótkoterminowe JWT są emitowane w ramach sesji o id SID z refresh tokenem.
/// Baza danych przechowuje dane o sesji, a z użyciem krótkoterminowej pamięci cache walidacja sesji
/// jest tańsza.
/// Sesja się kończy przy wylogowaniu, zmianie hasła, zablokowaniu/usunięciu konta, absolutnemu przedawnieniu całej sesji, jeżeli długo trwa, 
/// ponownym użyciu tego samego tokenu odświeżania albo po braku aktywności użytkownika przez czas określony przez administratora.
/// </summary>
public sealed class SessionService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    IMemoryCache cache,
    IOptions<JwtOptions> jwtOptions,
    IOptions<SessionOptions> sessionOptions,
    ISecuritySettingsService settings,
    IAuditLogService audit,
    IAlertService alerts) : ISessionService
{
    private static readonly TimeSpan SnapshotLifetime = TimeSpan.FromMinutes(5);

    public async Task<IssuedTokens> CreateAsync(ApplicationUser user, IList<string> roles, bool mustChangePassword, string? ip)
    {
        var now = DateTime.UtcNow;
        var sid = Guid.NewGuid().ToString("N");
        var (refreshToken, refreshHash) = NewRefreshToken(sid);

        db.UserSessions.Add(new UserSession
        {
            Id = sid,
            UserId = user.Id,
            CreatedAt = now,
            LastActivityAt = now,
            AbsoluteExpiresAt = now.AddHours(sessionOptions.Value.AbsoluteLifetimeHours),
            RefreshTokenHash = refreshHash,
            MustChangePassword = mustChangePassword,
            Ip = ip is { Length: > 64 } ? ip[..64] : ip
        });
        await db.SaveChangesAsync();

        // Losowe usuwanie martwych sesji.
        if (Random.Shared.Next(20) == 0)
        {
            await db.UserSessions
                .Where(s => s.AbsoluteExpiresAt < now.AddDays(-1) || (s.RevokedAt != null && s.RevokedAt < now.AddDays(-7)))
                .ExecuteDeleteAsync();
        }

        var (token, expires) = CreateAccessToken(user, roles, sid);
        return new IssuedTokens(sid, token, expires, refreshToken);
    }

    public async Task<RefreshOutcome> RefreshAsync(string refreshToken, string? ip)
    {
        var parts = refreshToken.Split('.', 2);
        if (parts.Length != 2 || parts[0].Length != 32 || parts[1].Length == 0)
            throw Expired();

        var sid = parts[0];
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sid) ?? throw Expired();
        var presented = Hash(parts[1]);

        // Wcześniej odświeżony token jest znów użyty - to oznacza incydent
        if (session.PreviousRefreshTokenHash is not null && Same(presented, session.PreviousRefreshTokenHash))
        {
            if (session.RevokedAt is null)
            {
                await RevokeAsync(sid, "refresh_token_reuse");
                var userName = (await userManager.FindByIdAsync(session.UserId))?.UserName;
                await audit.LogAsync(AuditActions.TokenReuse, AuditResult.Denied,
                    "A rotated refresh token was presented again; the session was revoked.", userName);
                await alerts.RaiseAsync(AlertType.RefreshTokenReuse, AlertSeverity.High,
                    $"Refresh token reuse detected for '{userName}': the session was revoked.", userName, ip);
            }

            throw Expired();
        }

        if (!Same(presented, session.RefreshTokenHash) || session.RevokedAt is not null)
            throw Expired();

        var now = DateTime.UtcNow;
        var adminSecurityConfig = await settings.GetAsync();
        var snapshot = await GetSnapshotAsync(sid);
        var lastActivity = snapshot?.LastActivityAt ?? session.LastActivityAt;

        if (now > session.AbsoluteExpiresAt)
        {
            await RevokeAsync(sid, "absolute_timeout");
            throw Expired();
        }

        if (now - lastActivity > TimeSpan.FromMinutes(adminSecurityConfig.InactivityTimeoutMinutes))
        {
            await RevokeAsync(sid, "inactivity");
            var inactiveUser = await userManager.FindByIdAsync(session.UserId);
            await audit.LogAsync(AuditActions.SessionExpired, AuditResult.Denied,
                $"Session voided after {adminSecurityConfig.InactivityTimeoutMinutes} minute(s) of inactivity.", inactiveUser?.UserName);
            throw Expired();
        }

        var user = await userManager.FindByIdAsync(session.UserId);
        if (user is null || user.IsBlocked || user.IsHoneypot)
        {
            await RevokeAsync(sid, "account_unavailable");
            throw Expired();
        }

        var passwordExpired = adminSecurityConfig.PasswordValidityDays > 0 && user.PasswordChangedAt is { } changed &&
                              changed.AddDays(adminSecurityConfig.PasswordValidityDays) < DateTimeOffset.UtcNow;
        var mustChange = session.MustChangePassword || user.MustChangePassword || passwordExpired;

        // przy rotowaniu tokenu odświeżającego, stary token jest "użytym", więc
        // w razie ponownego użycia można wykryć i zgłosić incydent.
        var (newRefreshToken, newHash) = NewRefreshToken(sid);
        session.PreviousRefreshTokenHash = session.RefreshTokenHash;
        session.RefreshTokenHash = newHash;
        session.LastActivityAt = now;
        session.MustChangePassword = mustChange;
        await db.SaveChangesAsync();

        if (snapshot is not null)
        {
            lock (snapshot.Gate)
            {
                snapshot.LastActivityAt = now;
                snapshot.LastPersistedAt = now;
                snapshot.MustChange = mustChange;
            }
        }

        var roles = await userManager.GetRolesAsync(user);
        var (token, expires) = CreateAccessToken(user, roles, sid);
        return new RefreshOutcome(new IssuedTokens(sid, token, expires, newRefreshToken), user, roles, mustChange);
    }

    public async Task<SessionValidation> ValidateAndTouchAsync(string sessionId)
    {
        var snapshot = await GetSnapshotAsync(sessionId);
        if (snapshot is null)
            return new SessionValidation(SessionState.NotFound, null, false);

        var now = DateTime.UtcNow;
        var adminSecurityConfig = await settings.GetAsync();
        var timeout = TimeSpan.FromMinutes(adminSecurityConfig.InactivityTimeoutMinutes);
        var throttle = TimeSpan.FromSeconds(sessionOptions.Value.ActivityWriteThrottleSeconds);

        SessionState state;
        var persist = false;
        lock (snapshot.Gate)
        {
            if (snapshot.Revoked)
                state = SessionState.Revoked;
            else if (now > snapshot.AbsoluteExpiresAt)
                state = SessionState.AbsoluteExpired;
            else if (now - snapshot.LastActivityAt > timeout)
                state = SessionState.Inactive;
            else
            {
                state = SessionState.Active;
                snapshot.LastActivityAt = now;
                if (now - snapshot.LastPersistedAt >= throttle)
                {
                    persist = true;
                    snapshot.LastPersistedAt = now;
                }
            }
        }

        if (state is SessionState.Inactive or SessionState.AbsoluteExpired)
        {
            await RevokeAsync(sessionId, state == SessionState.Inactive ? "inactivity" : "absolute_timeout");
        }
        else if (persist)
        {
            await db.UserSessions.Where(s => s.Id == sessionId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastActivityAt, now));
        }

        return new SessionValidation(state, snapshot.UserId, snapshot.MustChange);
    }

    public async Task RevokeAsync(string sessionId, string reason)
    {
        var now = DateTime.UtcNow;
        await db.UserSessions.Where(s => s.Id == sessionId && s.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.RevokedReason, reason));

        MarkRevoked(sessionId);
    }

    public async Task RevokeAllForUserAsync(string userId, string reason)
    {
        var now = DateTime.UtcNow;
        var ids = await db.UserSessions.Where(s => s.UserId == userId && s.RevokedAt == null)
            .Select(s => s.Id).ToListAsync();
        if (ids.Count == 0)
            return;

        await db.UserSessions.Where(s => s.UserId == userId && s.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.RevokedReason, reason));

        foreach (var id in ids)
            MarkRevoked(id);
    }

    // ------------------------------------------------------------------ internals

    private async Task<Snapshot?> GetSnapshotAsync(string sessionId)
    {
        var key = CacheKey(sessionId);
        if (cache.TryGetValue(key, out Snapshot? cached) && cached is not null)
            return cached;

        var session = await db.UserSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sessionId);
        if (session is null)
            return null;

        var snapshot = new Snapshot
        {
            UserId = session.UserId,
            LastActivityAt = session.LastActivityAt,
            LastPersistedAt = session.LastActivityAt,
            AbsoluteExpiresAt = session.AbsoluteExpiresAt,
            Revoked = session.RevokedAt is not null,
            MustChange = session.MustChangePassword
        };
        cache.Set(key, snapshot, SnapshotLifetime);
        return snapshot;
    }

    private void MarkRevoked(string sessionId)
    {
        if (cache.TryGetValue(CacheKey(sessionId), out Snapshot? snapshot) && snapshot is not null)
        {
            lock (snapshot.Gate)
                snapshot.Revoked = true;
        }
    }

    private (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(ApplicationUser user, IList<string> roles, string sid)
    {
        var options = jwtOptions.Value;
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SecretKey!));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        List<Claim> claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email!),
            new Claim(JwtRegisteredClaimNames.Sid, sid),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(CyberAppClaimTypes.UserName, user.UserName!),
            ..roles.Select(role => new Claim(ClaimTypes.Role, role))
        ];

        var expires = DateTime.UtcNow.AddMinutes(options.ExpirationInMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expires,
            SigningCredentials = credentials,
            Issuer = options.Issuer,
            Audience = options.Audience
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.WriteToken(handler.CreateToken(descriptor));
        return (token, new DateTimeOffset(expires, TimeSpan.Zero));
    }

    private static (string Token, string Hash) NewRefreshToken(string sid)
    {
        var secret = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        return ($"{sid}.{secret}", Hash(secret));
    }

    private static string Hash(string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret))).ToLowerInvariant();

    private static bool Same(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    private static UnauthorizedException Expired() =>
        new("The session has expired. Sign in again.", ErrorCodes.SessionExpired);

    private static string CacheKey(string sid) => $"session:{sid}";

    private sealed class Snapshot
    {
        public object Gate { get; } = new();
        public required string UserId { get; init; }
        public DateTime LastActivityAt { get; set; }
        public DateTime LastPersistedAt { get; set; }
        public DateTime AbsoluteExpiresAt { get; init; }
        public bool Revoked { get; set; }
        public bool MustChange { get; set; }
    }
}