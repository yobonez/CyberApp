using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Helpers;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Models;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Errors;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace CyberApp.ApplicationService.Services;

/// <summary>
/// Serce mechanizmów uwierzytelniania użytkowników. 
/// Rejestracja, logowanie, blokady, honeypoty, OTP, wygasanie haseł, 2FA TOTP, odświeżanie sesji,
/// wylogowanie, zmiana hasła, zarządzanie 2FA
/// </summary>
public sealed class UserService(
    IIdentityService identity,
    ISessionService sessions,
    ILoginAttemptService attempts,
    ISecuritySettingsService settings,
    IAlertService alerts,
    IAuditLogService audit,
    IHoneytokenService honeytokens,
    IEmailService email,
    IQrCodeService qrCodes,
    IClientAuditContext client,
    IMemoryCache cache,
    IOptions<OneTimePasswordOptions> oneTimePasswordOptions) : IUserService
{
    private const string TemporaryPasswordReason = "temporary_password";
    private const string PasswordExpiredReason = "password_expired";
    private const int MaxTwoFactorTicketAttempts = 5;

    // ------------------------------------------------------------------ registration / creation

    public async Task CreateAsync(CreateUserDto createUserDto, string password, string role = "Reader", bool byAdmin = false)
    {
        if (await identity.UserExistByNameAsync(createUserDto.UserName) ||
            await identity.UserExistByEmailAsync(createUserDto.Email))
        {
            // Deliberately vague: do not confirm which of the two values is taken.
            throw new AlreadyExistsException("An account with the provided data already exists.", ErrorCodes.RegistrationFailed);
        }

        DateTimeOffset? temporaryExpiresAt = null;
        if (byAdmin)
        {
            password = OneTimePasswordGenerator.GenerateFourWordPassphrase();
            temporaryExpiresAt = DateTimeOffset.UtcNow.AddHours(oneTimePasswordOptions.Value.ValidityHours);
            createUserDto.TemporaryPassword = password;
        }

        var outcome = await identity.CreateUserAsync(createUserDto, password, role, byAdmin, temporaryExpiresAt);
        if (!outcome.Succeeded)
            throw IdentityErrorMapper.ToValidationException(outcome);

        var user = await identity.FindByEmailAsync(createUserDto.Email)
            ?? throw new InvalidOperationException("The created user could not be loaded.");

        if (byAdmin)
        {
            AccountEmails.SendTemporaryPassword(email, user.Email!, user.UserName!, password,
                oneTimePasswordOptions.Value.ValidityHours);
            await audit.LogAsync(AuditActions.UserCreated, AuditResult.Success,
                $"User '{user.UserName}' ({role}) created with a one-time password.");
        }
        else
        {
            var token = await identity.GenerateEmailConfirmationTokenAsync(user);
            var callback = QueryHelpers.AddQueryString(createUserDto.CallbackUrl, new Dictionary<string, string?>
            {
                { "verifyToken", token },
                { "email", user.Email }
            });
            AccountEmails.SendEmailVerification(email, user.Email!, callback);
        }
    }

    public async Task<LoginResponseDto> RegisterAsync(SignUpRequest request, string callbackUrl)
    {
        await CreateAsync(new CreateUserDto
        {
            Email = request.Email.Trim(),
            UserName = request.Username.Trim(),
            CallbackUrl = callbackUrl
        }, request.Password);

        var user = await identity.FindByEmailAsync(request.Email.Trim())
            ?? throw new InvalidOperationException("The registered user could not be loaded.");

        await audit.LogAsync(AuditActions.Register, AuditResult.Success,
            $"Account '{user.UserName}' registered.", user.UserName);

        return await IssueSessionAsync(user, reason: null);
    }

    public async Task VerifyEmailAsync(string email, string token)
    {
        var user = await identity.FindByEmailAsync(Normalize(email));
        var outcome = user is null || user.IsHoneypot
            ? IdentityOutcome.Failed("InvalidToken", "invalid")
            : await identity.ConfirmEmailAsync(user, token);

        if (!outcome.Succeeded)
            throw new BadRequestException("The verification code is invalid or has expired.");

        await audit.LogAsync(AuditActions.EmailVerified, AuditResult.Success, $"E-mail of '{user!.UserName}' verified.", user.UserName);
    }

    // ------------------------------------------------------------------ login

    public async Task<LoginResponseDto> LoginAsync(LoginRequest request)
    {
        var ip = client.Ip;
        var key = Normalize(request.Email);

        // 1. Honeypot form field: only a bot fills a field no human can see.
        if (!string.IsNullOrWhiteSpace(request.Website))
        {
            identity.BurnPasswordCheck(request.Password);
            await audit.LogAsync(AuditActions.BotDetected, AuditResult.Denied,
                $"Hidden honeypot field was filled in the login form (login '{key}').", key);
            await alerts.RaiseAsync(AlertType.BotDetected, AlertSeverity.Medium,
                $"Bot detected: hidden login field was filled (login '{key}').", key, ip);
            await RegisterIpFailureAsync(ip, key);
            throw InvalidCredentials();
        }

        // 2. Per-IP limit, independent of the login name (password spraying).
        if (await attempts.GetIpBlockRemainingAsync(ip) is { } ipRemaining)
        {
            await audit.LogAsync(AuditActions.LoginBlocked, AuditResult.Denied,
                $"Login attempt from a temporarily blocked IP address (login '{key}').", key);
            throw Locked(ipRemaining);
        }

        var user = await identity.FindByEmailAsync(key);

        // 3. Trap account: any use is an incident and never yields a session.
        if (user is { IsHoneypot: true })
        {
            identity.BurnPasswordCheck(request.Password);
            await honeytokens.OnAccountUsedAsync(user.UserName!, ip);
            await RegisterIpFailureAsync(ip, key);
            throw InvalidCredentials();
        }

        // 4. Account lockout. Unknown login names are tracked too, so this cannot be used to enumerate accounts.
        if (await attempts.GetLockRemainingAsync(key, user) is { } lockRemaining)
        {
            await audit.LogAsync(AuditActions.LoginBlocked, AuditResult.Denied,
                $"Login attempt on locked account '{key}'.", key);
            throw Locked(lockRemaining);
        }

        // 5. Password. Unknown accounts still burn one hash verification (no timing oracle).
        var passwordCorrect = false;
        if (user is null)
            identity.BurnPasswordCheck(request.Password);
        else
            passwordCorrect = await identity.CheckPasswordAsync(user, request.Password);

        if (!passwordCorrect)
            throw await FailLoginAsync(key, user, "wrong credentials");

        // 6. Manual block by an administrator (only revealed after the correct password).
        if (user!.IsBlocked)
        {
            await audit.LogAsync(AuditActions.LoginBlocked, AuditResult.Denied,
                $"Login attempt on account '{user.UserName}' blocked by an administrator.", user.UserName);
            throw new ForbiddenException("This account has been blocked. Contact an administrator.", ErrorCodes.AccountBlocked);
        }

        // 7. One-time password (single use, limited validity) / expired password.
        var adminSecurityConfig = await settings.GetAsync();
        string? reason = null;

        if (user.MustChangePassword)
        {
            if (user.TemporaryPasswordExpiresAt is not null &&
                (user.TemporaryPasswordUsedAt is not null || user.TemporaryPasswordExpiresAt < DateTimeOffset.UtcNow))
            {
                await audit.LogAsync(AuditActions.LoginFailed, AuditResult.Failure,
                    $"One-time password of '{user.UserName}' was already used or has expired.", user.UserName);
                throw new UnauthorizedException(
                    "The one-time password was already used or has expired. Use \"Forgot password\" or ask an administrator for a new one.",
                    ErrorCodes.TemporaryPasswordExpired);
            }

            reason = TemporaryPasswordReason;
        }
        else if (IsPasswordExpired(user, adminSecurityConfig))
        {
            reason = PasswordExpiredReason;
        }

        // 8. Second factor.
        if (user.TwoFactorEnabled)
        {
            var ticket = CreateTwoFactorTicket(user.Id, reason);
            return new LoginResponseDto
            {
                RequiresTwoFactor = true,
                TwoFactorToken = ticket,
                UserName = user.UserName!,
                InactivityTimeoutMinutes = adminSecurityConfig.InactivityTimeoutMinutes
            };
        }

        return await CompleteLoginAsync(user, key, reason);
    }

    public async Task<LoginResponseDto> LoginTwoFactorAsync(TwoFactorLoginRequest request)
    {
        var ip = client.Ip;
        var cacheKey = TwoFactorCacheKey(request.TwoFactorToken);

        if (!cache.TryGetValue(cacheKey, out TwoFactorTicket? ticket) || ticket is null)
            throw new UnauthorizedException("The verification step has expired. Sign in again.", ErrorCodes.SessionExpired);

        var user = await identity.FindByIdAsync(ticket.UserId);
        if (user is null || user.IsBlocked || !user.TwoFactorEnabled)
        {
            cache.Remove(cacheKey);
            throw new UnauthorizedException("The verification step has expired. Sign in again.", ErrorCodes.SessionExpired);
        }

        var key = Normalize(user.Email!);

        if (await attempts.GetIpBlockRemainingAsync(ip) is { } ipRemaining)
            throw Locked(ipRemaining);
        if (await attempts.GetLockRemainingAsync(key, user) is { } lockRemaining)
        {
            await audit.LogAsync(AuditActions.LoginBlocked, AuditResult.Denied,
                $"Two-factor attempt on locked account '{user.UserName}'.", user.UserName);
            throw Locked(lockRemaining);
        }

        var code = request.Code.Trim();
        var codeCorrect = await identity.VerifyTwoFactorCodeAsync(user, code.Replace(" ", "").Replace("-", ""))
                          || await identity.RedeemRecoveryCodeAsync(user, code);

        if (!codeCorrect)
        {
            lock (ticket)
            {
                ticket.Attempts++;
                if (ticket.Attempts >= MaxTwoFactorTicketAttempts)
                    cache.Remove(cacheKey);
            }

            await audit.LogAsync(AuditActions.TwoFactorFailed, AuditResult.Failure,
                $"Invalid two-factor code for '{user.UserName}'.", user.UserName);
            throw await FailLoginAsync(key, user, "invalid two-factor code", TwoFactorInvalid());
        }

        cache.Remove(cacheKey);
        return await CompleteLoginAsync(user, key, ticket.Reason);
    }

    public async Task<LoginResponseDto> RefreshAsync(RefreshRequest request)
    {
        var outcome = await sessions.RefreshAsync(request.RefreshToken, client.Ip);
        var adminSecurityConfig = await settings.GetAsync();
        return BuildResponse(outcome.User, outcome.Roles, outcome.Tokens,
            outcome.MustChangePassword ? PasswordExpiredReason : null, adminSecurityConfig);
    }

    public async Task LogoutAsync()
    {
        if (!string.IsNullOrEmpty(client.SessionId))
            await sessions.RevokeAsync(client.SessionId, "logout");

        await audit.LogAsync(AuditActions.Logout, AuditResult.Success, "User logged out.");
    }

    // ------------------------------------------------------------------ password change / reset

    public async Task<LoginResponseDto> ChangePasswordAsync(string userId, ChangePasswordRequest request)
    {
        var user = await identity.FindByIdAsync(userId)
            ?? throw new UnauthorizedException("Authentication is required.");
        var key = Normalize(user.Email!);

        if (request.NewPassword != request.ConfirmNewPassword)
        {
            await audit.LogAsync(AuditActions.PasswordChangeFailed, AuditResult.Failure,
                "Password change rejected: confirmation does not match.", user.UserName);
            throw new ValidationException("confirmNewPassword", "The new password and its confirmation do not match.",
                ErrorCodes.PasswordMismatch);
        }

        // Guessing the old password with a stolen session must hit the same lockout as guessing it at login.
        if (await attempts.GetLockRemainingAsync(key, user) is { } lockRemaining)
        {
            await audit.LogAsync(AuditActions.PasswordChangeFailed, AuditResult.Denied,
                "Password change refused: account is locked.", user.UserName);
            throw Locked(lockRemaining);
        }

        if (!await identity.CheckPasswordAsync(user, request.OldPassword))
        {
            var result = await attempts.RegisterFailureAsync(key, user);
            await audit.LogAsync(AuditActions.PasswordChangeFailed, AuditResult.Failure,
                $"Password change rejected: wrong current password ({result.FailedAttempts}/{result.MaxAttempts}).", user.UserName);
            await alerts.EvaluateFailedLoginAsync(key, client.Ip);

            if (result.JustLocked)
            {
                await audit.LogAsync(AuditActions.AccountLocked, AuditResult.Denied,
                    $"Account '{user.UserName}' locked after too many failed attempts.", user.UserName);
                throw Locked(result.Remaining);
            }

            throw new BadRequestException("The current password is incorrect.", ErrorCodes.OldPasswordIncorrect);
        }

        var outcome = await identity.ChangePasswordAsync(user, request.OldPassword, request.NewPassword);
        if (!outcome.Succeeded)
        {
            await audit.LogAsync(AuditActions.PasswordChangeFailed, AuditResult.Failure,
                $"Password change rejected by the password policy ({string.Join(",", outcome.Errors.Select(e => e.Code))}).",
                user.UserName);
            throw IdentityErrorMapper.ToValidationException(outcome, "newPassword");
        }

        await attempts.RegisterSuccessAsync(key, user);
        await FinishPasswordChangeAsync(user);
        await audit.LogAsync(AuditActions.PasswordChanged, AuditResult.Success, "Password changed.", user.UserName);

        // The old sessions (possibly on other devices) are void now; continue with a fresh one.
        await sessions.RevokeAllForUserAsync(user.Id, "password_changed");
        return await IssueSessionAsync(user, reason: null);
    }

    public async Task SendForgotPasswordRequestAsync(ForgotPasswordDto dto)
    {
        var user = await identity.FindByEmailAsync(Normalize(dto.Email));

        await audit.LogAsync(AuditActions.PasswordResetRequested, AuditResult.Success,
            user is null ? "Password reset requested for an unknown address." : $"Password reset requested for '{user.UserName}'.",
            user?.UserName ?? Normalize(dto.Email));

        // The caller always gets the same answer, whether or not the account exists.
        if (user is null || user.IsHoneypot || user.IsBlocked)
            return;

        var token = await identity.GeneratePasswordResetTokenAsync(user);
        var callback = QueryHelpers.AddQueryString(dto.CallbackUrl, new Dictionary<string, string?>
        {
            { "resetToken", token },
            { "email", user.Email }
        });
        AccountEmails.SendPasswordReset(email, user.Email!, callback);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request)
    {
        if (request.NewPassword != request.ConfirmNewPassword)
            throw new ValidationException("confirmNewPassword", "The new password and its confirmation do not match.",
                ErrorCodes.PasswordMismatch);

        var user = await identity.FindByEmailAsync(Normalize(request.Email));
        var outcome = user is null || user.IsHoneypot
            ? IdentityOutcome.Failed("InvalidToken", "Invalid token.")
            : await identity.ResetPasswordAsync(user, request.ResetCode, request.NewPassword);

        if (!outcome.Succeeded)
        {
            await audit.LogAsync(AuditActions.PasswordResetFailed, AuditResult.Failure,
                $"Password reset failed ({string.Join(",", outcome.Errors.Select(e => e.Code))}).",
                user?.UserName ?? Normalize(request.Email));

            if (outcome.Errors.Any(e => e.Code == "InvalidToken"))
                throw new BadRequestException("The reset code is invalid or has expired.");

            throw IdentityErrorMapper.ToValidationException(outcome, "newPassword");
        }

        await FinishPasswordChangeAsync(user!);
        await sessions.RevokeAllForUserAsync(user!.Id, "password_reset");
        await audit.LogAsync(AuditActions.PasswordReset, AuditResult.Success, "Password reset with an e-mailed token.", user.UserName);
    }

    // ------------------------------------------------------------------ current user / 2FA

    public async Task<CurrentUserDto> GetCurrentUserAsync(string userId)
    {
        var user = await identity.FindByIdAsync(userId)
            ?? throw new UnauthorizedException("Authentication is required.");
        var adminSecurityConfig = await settings.GetAsync();

        return new CurrentUserDto
        {
            Id = user.Id,
            UserName = user.UserName!,
            Email = user.Email!,
            Roles = (await identity.GetRolesAsync(user)).ToList(),
            MustChangePassword = user.MustChangePassword || IsPasswordExpired(user, adminSecurityConfig),
            TwoFactorEnabled = user.TwoFactorEnabled,
            InactivityTimeoutMinutes = adminSecurityConfig.InactivityTimeoutMinutes,
            PasswordExpiresAt = PasswordExpiry(user, adminSecurityConfig)
        };
    }

    public async Task<TwoFactorStatusDto> GetTwoFactorStatusAsync(string userId)
    {
        var user = await RequireUserAsync(userId);
        return new TwoFactorStatusDto
        {
            Enabled = user.TwoFactorEnabled,
            RecoveryCodesLeft = user.TwoFactorEnabled ? await identity.CountRecoveryCodesAsync(user) : 0
        };
    }

    public async Task<TwoFactorSetupDto> BeginTwoFactorSetupAsync(string userId)
    {
        var user = await RequireUserAsync(userId);
        if (user.TwoFactorEnabled)
            throw new BadRequestException("Two-factor authentication is already enabled.");

        var setup = await identity.GetAuthenticatorSetupAsync(user);
        return new TwoFactorSetupDto
        {
            SharedKey = setup.SharedKey,
            AuthenticatorUri = setup.AuthenticatorUri,
            QrCodePngBase64 = Convert.ToBase64String(qrCodes.GeneratePng(setup.AuthenticatorUri))
        };
    }

    public async Task<RecoveryCodesDto> EnableTwoFactorAsync(string userId, TwoFactorEnableRequest request)
    {
        var user = await RequireUserAsync(userId);
        if (user.TwoFactorEnabled)
            throw new BadRequestException("Two-factor authentication is already enabled.");

        if (!await identity.VerifyTwoFactorCodeAsync(user, request.Code.Replace(" ", "").Replace("-", "")))
        {
            await audit.LogAsync(AuditActions.TwoFactorFailed, AuditResult.Failure,
                "Two-factor enrollment: wrong confirmation code.", user.UserName);
            throw TwoFactorInvalid();
        }

        var codes = await identity.EnableTwoFactorAsync(user);
        await audit.LogAsync(AuditActions.TwoFactorEnabled, AuditResult.Success, "TOTP two-factor authentication enabled.", user.UserName);
        return new RecoveryCodesDto { RecoveryCodes = codes.ToList() };
    }

    public async Task DisableTwoFactorAsync(string userId, TwoFactorDisableRequest request)
    {
        var user = await RequireUserAsync(userId);
        var key = Normalize(user.Email!);

        if (!user.TwoFactorEnabled)
            throw new BadRequestException("Two-factor authentication is not enabled.");

        if (await attempts.GetLockRemainingAsync(key, user) is { } lockRemaining)
            throw Locked(lockRemaining);

        var code = request.Code.Trim();
        var valid = await identity.CheckPasswordAsync(user, request.Password)
                    && (await identity.VerifyTwoFactorCodeAsync(user, code.Replace(" ", "").Replace("-", ""))
                        || await identity.RedeemRecoveryCodeAsync(user, code));

        if (!valid)
        {
            await audit.LogAsync(AuditActions.TwoFactorFailed, AuditResult.Failure,
                "Disabling two-factor authentication failed: wrong password or code.", user.UserName);
            throw await FailLoginAsync(key, user, "failed to disable two-factor", TwoFactorInvalid());
        }

        await identity.DisableTwoFactorAsync(user);
        await audit.LogAsync(AuditActions.TwoFactorDisabled, AuditResult.Success, "TOTP two-factor authentication disabled.", user.UserName);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<LoginResponseDto> CompleteLoginAsync(ApplicationUser user, string key, string? reason)
    {
        await attempts.RegisterSuccessAsync(key, user);

        if (reason == TemporaryPasswordReason)
        {
            // One-time: this password can never open another session.
            user.TemporaryPasswordUsedAt = DateTimeOffset.UtcNow;
            await identity.SaveAsync(user);
        }

        var response = await IssueSessionAsync(user, reason);

        await audit.LogAsync(AuditActions.LoginSuccess, AuditResult.Success,
            reason is null ? "Login successful." : $"Login successful; password change required ({reason}).",
            user.UserName);
        await alerts.EvaluateSuccessfulLoginAsync(user.UserName!, client.Ip);

        return response;
    }

    private async Task<LoginResponseDto> IssueSessionAsync(ApplicationUser user, string? reason)
    {
        var roles = await identity.GetRolesAsync(user);
        var adminSecurityConfig = await settings.GetAsync();
        var tokens = await sessions.CreateAsync(user, roles, reason is not null, client.Ip);
        return BuildResponse(user, roles, tokens, reason, adminSecurityConfig);
    }

    private static LoginResponseDto BuildResponse(
        ApplicationUser user,
        IList<string> roles,
        IssuedTokens tokens,
        string? reason,
        SecuritySettingsDto config) => new()
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            UserName = user.UserName!,
            Email = user.Email!,
            Roles = roles.ToList(),
            MustChangePassword = reason is not null,
            PasswordChangeReason = reason,
            InactivityTimeoutMinutes = config.InactivityTimeoutMinutes,
            PasswordExpiresAt = PasswordExpiry(user, config)
        };

    /// <summary>Counts the failure, audits/alerts and returns the exception to throw (invalid credentials, or "locked" once the limit is hit).</summary>
    private async Task<AppException> FailLoginAsync(string key, ApplicationUser? user, string why, AppException? unlockedError = null)
    {
        var result = await attempts.RegisterFailureAsync(key, user);

        await audit.LogAsync(AuditActions.LoginFailed, AuditResult.Failure,
            $"Failed login for '{key}' ({why}; attempt {result.FailedAttempts}/{result.MaxAttempts}).",
            user?.UserName ?? key);
        await alerts.EvaluateFailedLoginAsync(key, client.Ip);
        await RegisterIpFailureAsync(client.Ip, key);

        if (result.JustLocked)
        {
            await audit.LogAsync(AuditActions.AccountLocked, AuditResult.Denied,
                $"Account '{user?.UserName ?? key}' locked for {Math.Ceiling(result.Remaining.TotalMinutes)} minute(s) after {result.MaxAttempts} failed logins.",
                user?.UserName ?? key);
            return Locked(result.Remaining);
        }

        return unlockedError ?? InvalidCredentials();
    }

    private async Task RegisterIpFailureAsync(string ip, string key)
    {
        if (await attempts.RegisterIpFailureAsync(ip))
        {
            await audit.LogAsync(AuditActions.IpBlocked, AuditResult.Denied,
                $"IP address {ip} blocked after too many failed logins (last login name '{key}').", key);
            await alerts.RaiseAsync(AlertType.IpBlocked, AlertSeverity.High,
                $"IP address {ip} blocked after too many failed logins across accounts (possible password spraying).", key, ip);
        }
    }

    private async Task FinishPasswordChangeAsync(ApplicationUser user)
    {
        user.MustChangePassword = false;
        user.TemporaryPasswordExpiresAt = null;
        user.TemporaryPasswordUsedAt = null;
        await identity.RecordPasswordAsync(user);
    }

    private async Task<ApplicationUser> RequireUserAsync(string userId) =>
        await identity.FindByIdAsync(userId) ?? throw new UnauthorizedException("Authentication is required.");

    private static bool IsPasswordExpired(ApplicationUser user, SecuritySettingsDto config) =>
        PasswordExpiry(user, config) is { } expiresAt && expiresAt < DateTimeOffset.UtcNow;

    private static DateTimeOffset? PasswordExpiry(ApplicationUser user, SecuritySettingsDto config) =>
        config.PasswordValidityDays > 0 && user.PasswordChangedAt is { } changedAt
            ? changedAt.AddDays(config.PasswordValidityDays)
            : null;

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    private static UnauthorizedException InvalidCredentials() =>
        new("Login lub hasło niepoprawne", ErrorCodes.InvalidCredentials);

    private static UnauthorizedException TwoFactorInvalid() =>
        new("The verification code is invalid.", ErrorCodes.TwoFactorInvalid);

    private static TooManyRequestsException Locked(TimeSpan remaining) =>
        new("Too many failed attempts. Try again later.", remaining, ErrorCodes.AccountLocked);

    private string CreateTwoFactorTicket(string userId, string? reason)
    {
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        cache.Set(TwoFactorCacheKey(token), new TwoFactorTicket(userId, reason), TimeSpan.FromMinutes(5));
        return token;
    }

    private static string TwoFactorCacheKey(string token) => $"2fa:{token}";

    private sealed class TwoFactorTicket(string userId, string? reason)
    {
        public string UserId { get; } = userId;
        public string? Reason { get; } = reason;
        public int Attempts { get; set; }
    }
}