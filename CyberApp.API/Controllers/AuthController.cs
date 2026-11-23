using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Errors;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CyberApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    IUserService userService,
    ITurnstileService turnstileService,
    IAuditLogService audit,
    IOptions<PublicUrlOptions> publicUrl) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedException("Authentication is required.");

    // ------------------------------------------------------------------ sign-up / sign-in

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<LoginResponseDto>> Register(SignUpRequest signUpRequest)
    {
        await EnsureCaptchaAsync(signUpRequest.TurnstileToken, "register");
        return Ok(await userService.RegisterAsync(signUpRequest, CallbackUrl("verifyEmail")));
    }

    [AllowAnonymous]
    [HttpPost("verifyEmail")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest verifyEmailRequest)
    {
        await userService.VerifyEmailAsync(verifyEmailRequest.Email, verifyEmailRequest.Code);
        return Ok(verifyEmailRequest.Email);
    }

    [AllowAnonymous]
    [HttpPost]
    [EndpointSummary("Sign in (password step). May answer RequiresTwoFactor or MustChangePassword.")]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginRequest request)
    {
        await EnsureCaptchaAsync(request.TurnstileToken, "login");
        return Ok(await userService.LoginAsync(request));
    }

    [AllowAnonymous]
    [HttpPost("login/2fa")]
    [EndpointSummary("Sign in (TOTP / recovery code step)")]
    public async Task<ActionResult<LoginResponseDto>> LoginTwoFactor(TwoFactorLoginRequest request) =>
        Ok(await userService.LoginTwoFactorAsync(request));

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EndpointSummary("Exchange a refresh token for a new access/refresh token pair")]
    public async Task<ActionResult<LoginResponseDto>> Refresh(RefreshRequest request) =>
        Ok(await userService.RefreshAsync(request));

    [HttpPost("logout")]
    [Authorize]
    [EndpointSummary("Void the current session")]
    public async Task<IActionResult> Logout()
    {
        await userService.LogoutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserDto>> Me() =>
        Ok(await userService.GetCurrentUserAsync(CurrentUserId));

    // ------------------------------------------------------------------ passwords

    [HttpPost("changePassword")]
    [Authorize]
    [EndpointSummary("Change the password (CAPTCHA, old password, new password twice). Returns a fresh session.")]
    public async Task<ActionResult<LoginResponseDto>> ChangePassword(ChangePasswordRequest changePasswordRequest)
    {
        await EnsureCaptchaAsync(changePasswordRequest.TurnstileToken, "change password");
        return Ok(await userService.ChangePasswordAsync(CurrentUserId, changePasswordRequest));
    }

    [HttpPost("forgotPassword")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest forgotPasswordRequest)
    {
        await EnsureCaptchaAsync(forgotPasswordRequest.TurnstileToken, "forgot password");

        var dto = new ForgotPasswordDto
        {
            Email = forgotPasswordRequest.Email,
            CallbackUrl = CallbackUrl("resetPassword")
        };

        await userService.SendForgotPasswordRequestAsync(dto);
        return Ok("success");
    }

    [HttpPost("sendResetPassword")]
    [AllowAnonymous]
    public async Task<IActionResult> SendResetPassword(ResetPasswordRequest resetPasswordRequest)
    {
        await EnsureCaptchaAsync(resetPasswordRequest.TurnstileToken, "reset password");
        await userService.ResetPasswordAsync(resetPasswordRequest);
        return Ok("success");
    }

    // ------------------------------------------------------------------ two-factor (TOTP)

    [HttpGet("2fa/status")]
    [Authorize]
    public async Task<ActionResult<TwoFactorStatusDto>> TwoFactorStatus() =>
        Ok(await userService.GetTwoFactorStatusAsync(CurrentUserId));

    [HttpPost("2fa/setup")]
    [Authorize]
    [EndpointSummary("Start TOTP enrollment: shared key, otpauth:// URI and QR code")]
    public async Task<ActionResult<TwoFactorSetupDto>> TwoFactorSetup() =>
        Ok(await userService.BeginTwoFactorSetupAsync(CurrentUserId));

    [HttpPost("2fa/enable")]
    [Authorize]
    [EndpointSummary("Confirm enrollment with a code; returns the one-time recovery codes")]
    public async Task<ActionResult<RecoveryCodesDto>> TwoFactorEnable(TwoFactorEnableRequest request) =>
        Ok(await userService.EnableTwoFactorAsync(CurrentUserId, request));

    [HttpPost("2fa/disable")]
    [Authorize]
    public async Task<IActionResult> TwoFactorDisable(TwoFactorDisableRequest request)
    {
        await userService.DisableTwoFactorAsync(CurrentUserId, request);
        return NoContent();
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Server-side Turnstile verification. A form without a valid token is rejected (and audited).</summary>
    private async Task EnsureCaptchaAsync(string? token, string purpose)
    {
        if (await turnstileService.VerifyTokenAsync(token ?? string.Empty, HttpContext.RequestAborted))
            return;

        await audit.LogAsync(AuditActions.CaptchaFailed, AuditResult.Denied, $"CAPTCHA verification failed ({purpose}).");
        throw new ForbiddenException("The security check failed. Please try again.", ErrorCodes.CaptchaFailed);
    }

    /// <summary>
    /// Link target for e-mails. Uses PublicUrl:BaseUrl when configured; the request's Host header is client-controlled
    /// and must not decide where a password-reset link points in production.
    /// </summary>
    private string CallbackUrl(string path)
    {
        var configured = publicUrl.Value.BaseUrl;
        if (!string.IsNullOrWhiteSpace(configured))
            return $"{configured.TrimEnd('/')}/{path}";

        var uri = new Uri(Request.GetDisplayUrl());
        return $"{uri.Scheme}://{uri.Authority}/{path}";
    }
}
