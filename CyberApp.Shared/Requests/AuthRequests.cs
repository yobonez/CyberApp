using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class RefreshRequest
{
    [Required, MaxLength(512)]
    public required string RefreshToken { get; set; }
}

public class TwoFactorLoginRequest
{
    [Required, MaxLength(512)]
    public required string TwoFactorToken { get; set; }

    /// <summary>A 6-digit TOTP code or one of the single-use recovery codes.</summary>
    [Required, MaxLength(64)]
    public required string Code { get; set; }
}

public class TwoFactorEnableRequest
{
    [Required, MaxLength(32)]
    public required string Code { get; set; }
}

public class TwoFactorDisableRequest
{
    [Required, MaxLength(256)]
    public required string Password { get; set; }

    [Required, MaxLength(64)]
    public required string Code { get; set; }
}
