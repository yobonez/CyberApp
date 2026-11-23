namespace CyberApp.Shared.DTO;

/// <summary>Result of a login / refresh / forced password change.</summary>
public class LoginResponseDto
{
    /// <summary>Short-lived JWT. Empty while <see cref="RequiresTwoFactor"/> is true.</summary>
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTimeOffset AccessTokenExpiresAt { get; set; }

    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];

    /// <summary>The user must set their own password before anything else is allowed.</summary>
    public bool MustChangePassword { get; set; }

    /// <summary><c>temporary_password</c> or <c>password_expired</c> when <see cref="MustChangePassword"/> is set.</summary>
    public string? PasswordChangeReason { get; set; }

    /// <summary>Step 1 of a TOTP login succeeded; call the 2FA endpoint with <see cref="TwoFactorToken"/>.</summary>
    public bool RequiresTwoFactor { get; set; }
    public string? TwoFactorToken { get; set; }

    /// <summary>Server-side inactivity timeout, so the client can mirror it.</summary>
    public int InactivityTimeoutMinutes { get; set; }
    public DateTimeOffset? PasswordExpiresAt { get; set; }
}

public class CurrentUserDto
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
    public bool MustChangePassword { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public int InactivityTimeoutMinutes { get; set; }
    public DateTimeOffset? PasswordExpiresAt { get; set; }
}

public class TwoFactorSetupDto
{
    /// <summary>Base32 shared key, grouped for manual entry.</summary>
    public string SharedKey { get; set; } = string.Empty;
    public string AuthenticatorUri { get; set; } = string.Empty;
    public string QrCodePngBase64 { get; set; } = string.Empty;
}

public class TwoFactorStatusDto
{
    public bool Enabled { get; set; }
    public int RecoveryCodesLeft { get; set; }
}

public class RecoveryCodesDto
{
    public List<string> RecoveryCodes { get; set; } = [];
}
