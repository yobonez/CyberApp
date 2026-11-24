namespace CyberApp.Shared.DTO;

public class LoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTimeOffset AccessTokenExpiresAt { get; set; }

    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];

    public bool MustChangePassword { get; set; }

    public string? PasswordChangeReason { get; set; }

    public bool RequiresTwoFactor { get; set; }
    public string? TwoFactorToken { get; set; }
    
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