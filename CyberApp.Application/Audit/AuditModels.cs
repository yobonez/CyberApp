namespace CyberApp.ApplicationService.Audit;

/// <summary>Outcome column of the audit log (exercise 3: success / error; plus "denied" for access control).</summary>
public enum AuditResult
{
    Success,
    Failure,
    Denied
}

/// <summary>Event types written to the CSV audit log (the "Action" column).</summary>
public static class AuditActions
{
    public const string LoginSuccess = "LOGIN_SUCCESS";
    public const string LoginFailed = "LOGIN_FAILED";
    public const string LoginBlocked = "LOGIN_BLOCKED";
    public const string AccountLocked = "ACCOUNT_LOCKED";
    public const string IpBlocked = "IP_BLOCKED";
    public const string BotDetected = "BOT_DETECTED";
    public const string CaptchaFailed = "CAPTCHA_FAILED";
    public const string Logout = "LOGOUT";
    public const string SessionExpired = "SESSION_EXPIRED";
    public const string TokenReuse = "REFRESH_TOKEN_REUSE";
    public const string Register = "REGISTER";
    public const string EmailVerified = "EMAIL_VERIFIED";
    public const string PasswordChanged = "PASSWORD_CHANGED";
    public const string PasswordChangeFailed = "PASSWORD_CHANGE_FAILED";
    public const string PasswordResetRequested = "PASSWORD_RESET_REQUESTED";
    public const string PasswordReset = "PASSWORD_RESET";
    public const string PasswordResetFailed = "PASSWORD_RESET_FAILED";
    public const string OneTimePasswordIssued = "ONE_TIME_PASSWORD_ISSUED";
    public const string UserCreated = "USER_CREATED";
    public const string UserUpdated = "USER_UPDATED";
    public const string UserDeleted = "USER_DELETED";
    public const string UserBlocked = "USER_BLOCKED";
    public const string UserUnblocked = "USER_UNBLOCKED";
    public const string RoleChanged = "ROLE_CHANGED";
    public const string SettingsChanged = "SETTINGS_CHANGED";
    public const string TwoFactorEnabled = "TWO_FACTOR_ENABLED";
    public const string TwoFactorDisabled = "TWO_FACTOR_DISABLED";
    public const string TwoFactorReset = "TWO_FACTOR_RESET";
    public const string TwoFactorFailed = "TWO_FACTOR_FAILED";
    public const string AccessDenied = "ACCESS_DENIED";
    public const string Alert = "ALERT";
    public const string AlertAcknowledged = "ALERT_ACKNOWLEDGED";
    public const string AuditExport = "AUDIT_EXPORT";
    public const string AuditVerify = "AUDIT_VERIFY";
    public const string HoneytokenAccount = "HONEYTOKEN_ACCOUNT";
    public const string HoneytokenArticle = "HONEYTOKEN_ARTICLE";
    public const string CanaryWebhook = "CANARY_WEBHOOK";
    public const string ArticleDeleted = "ARTICLE_DELETED";
}

/// <summary>Filter of the log viewer / export (all members optional).</summary>
public sealed record AuditLogFilter(
    string? User = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string? Action = null,
    string? Result = null);

/// <summary>A new row before sequence number and SHA-1 are assigned by the store.</summary>
public sealed record AuditRecord(
    DateTime TimestampUtc,
    string User,
    string Ip,
    string Host,
    string Action,
    string Description,
    string Result);

public sealed record AuditExport(string FileName, byte[] Content, int Rows);
