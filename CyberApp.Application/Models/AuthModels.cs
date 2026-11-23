using CyberApp.Domain.Entities.Identity;

namespace CyberApp.ApplicationService.Models;

public sealed record IssuedTokens(
    string SessionId,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken);

public enum SessionState
{
    Active,
    NotFound,
    Revoked,
    AbsoluteExpired,
    Inactive
}

public sealed record SessionValidation(SessionState State, string? UserId, bool MustChangePassword);

public sealed record RefreshOutcome(
    IssuedTokens Tokens,
    ApplicationUser User,
    IList<string> Roles,
    bool MustChangePassword);

public sealed record LockoutResult(bool IsLocked, bool JustLocked, TimeSpan Remaining, int FailedAttempts, int MaxAttempts);

public sealed record IdentityFailure(string Code, string Description);

public sealed record IdentityOutcome(bool Succeeded, IReadOnlyList<IdentityFailure> Errors)
{
    public static IdentityOutcome Success { get; } = new(true, []);

    public static IdentityOutcome Failed(string code, string description) =>
        new(false, [new IdentityFailure(code, description)]);

    public string Describe() => string.Join(" ", Errors.Select(e => e.Description));
}

public sealed record AuthenticatorSetup(string SharedKey, string AuthenticatorUri);
