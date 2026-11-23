namespace CyberApp.Shared.Errors;

/// <summary>
/// Stable, machine-readable error codes returned in the <c>code</c> member of every
/// API error response (RFC 9457 problem details). Clients switch on these codes; the
/// human-readable <c>detail</c> is intentionally generic and never reveals how the
/// backend reached its decision (for example whether a login name exists).
/// </summary>
public static class ErrorCodes
{
    public const string InvalidCredentials = "auth.invalid_credentials";
    public const string AccountLocked = "auth.locked";
    public const string AccountBlocked = "auth.account_blocked";
    public const string TemporaryPasswordExpired = "auth.temporary_password_expired";
    public const string PasswordChangeRequired = "auth.password_change_required";
    public const string TwoFactorInvalid = "auth.two_factor_invalid";
    public const string Unauthenticated = "auth.unauthenticated";
    public const string SessionExpired = "auth.session_expired";
    public const string TokenExpired = "auth.token_expired";
    public const string Forbidden = "auth.forbidden";

    public const string CaptchaFailed = "captcha.failed";
    public const string PasswordPolicy = "password.policy_violation";
    public const string PasswordMismatch = "password.confirmation_mismatch";
    public const string OldPasswordIncorrect = "password.old_incorrect";
    public const string Validation = "validation.failed";

    public const string RegistrationFailed = "registration.failed";
    public const string NotFound = "resource.not_found";
    public const string Conflict = "resource.conflict";
    public const string BadRequest = "request.invalid";
    public const string TooManyRequests = "rate_limit.exceeded";
    public const string OperationNotAllowed = "operation.not_allowed";
    public const string Internal = "server.error";
}
