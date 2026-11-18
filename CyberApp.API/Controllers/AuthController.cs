using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Mappers;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CyberApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IUserService userService) : ControllerBase
    //ITurnstileService turnstileService) : ControllerBase
{

    [HttpPost("register")]
    public async Task<IActionResult> Register(SignUpRequest signUpRequest)
    {
        //var isChallengePassed = await turnstileService.VerifyTokenAsync(signUpRequest.TurnstileToken);
        //if (!isChallengePassed)
        //    return BadRequest("Turnstile challenge failed.");

        Uri uri = new Uri(Request.GetDisplayUrl());

        var url = $"{uri.Scheme}://{uri.Authority}/verifyEmail";


        var createUserDto = new CreateUserDto()
        {
            Email = signUpRequest.Email,
            UserName = signUpRequest.Username,
            CallbackUrl = url
        };

        await userService.CreateAsync(createUserDto, signUpRequest.Password);
        var jwtToken = await userService.LoginAsync(signUpRequest.Email, signUpRequest.Password, isRegistering: true);

        return Ok(jwtToken);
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
    public async Task<IActionResult> Login(
        LoginRequest request
    )

    {
        //var isChallengePassed = await turnstileService.VerifyTokenAsync(request.TurnstileToken);
        //if (!isChallengePassed)
        //    return Forbid();

        var jwtToken = await userService.LoginAsync(request.Email, request.Password);
        return Ok(jwtToken);
    }

    [HttpPost("changePassword")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest changePasswordRequest)
    {
        var existingUserEmail = User.FindFirstValue(JwtRegisteredClaimNames.Email);
        if (existingUserEmail is null) return Unauthorized();

        var changePasswordDto = changePasswordRequest.ToDto(existingUserEmail);

        await userService.ChangePassword(changePasswordDto);
        return Ok("success");
    }


    [HttpPost("forgotPassword")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest forgotPasswordRequest)
    {
        //var isChallengePassed = await turnstileService.VerifyTokenAsync(forgotPasswordRequest.TurnstileToken);
        //if (!isChallengePassed)
        //    return Forbid();

        Uri uri = new Uri(Request.GetDisplayUrl());

        var url = $"{uri.Scheme}://{uri.Authority}/resetPassword";

        var dto = new ForgotPasswordDto()
        {
            Email = forgotPasswordRequest.Email,
            CallbackUrl = url
        };

        await userService.SendForgotPasswordRequestAsync(dto);

        return Ok("success");
    }

    [HttpPost("sendResetPassword")]
    [AllowAnonymous]
    public async Task<IActionResult> SendResetPassword(ResetPasswordRequest resetPasswordRequest)
    {
        //var isChallengePassed = await turnstileService.VerifyTokenAsync(resetPasswordRequest.TurnstileToken);
        //if (!isChallengePassed)
        //    return Forbid();

        var dto = new ResetPasswordDto()
        {
            Email = resetPasswordRequest.Email,
            NewPassword = resetPasswordRequest.NewPassword,
            ResetCode = resetPasswordRequest.ResetCode
        };

        await userService.ResetPasswordAsync(dto);

        return Ok("success");
    }

    [HttpPost("logout")]
    [Authorize]
    [EndpointSummary("Revoke the current JWT session")]
    public NoContent Logout([FromServices] ITokenRevocationService revocationService)
    {
        var sid = User.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;
        var expClaim = User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;

        if (!string.IsNullOrEmpty(sid) && long.TryParse(expClaim, out var expUnix))
        {
            var expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime;
            revocationService.RevokeSession(sid, expiresAtUtc);
        }

        return TypedResults.NoContent();
    }
}
