using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Mappers;
using CyberApp.Shared.Claims;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CyberApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IUserService userService) : ControllerBase
    //ITurnstileService turnstileService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(
        LoginRequest request
    )

    {
        //var isChallengePassed = await turnstileService.VerifyTokenAsync(request.TurnstileToken);
        //if (!isChallengePassed)
        //    return Forbid();

        var jwtToken = await userService.LoginAsync(request.Username, request.Password);
        return Ok(jwtToken);
    }

    [HttpPost("changePassword")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest changePasswordRequest)
    {
        var existingUserId = User.FindFirstValue(CyberAppClaimTypes.UserId);
        if (existingUserId is null) return Unauthorized();

        var changePasswordDto = changePasswordRequest.ToDto(existingUserId);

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

        Uri url = new Uri(Request.GetDisplayUrl());

        await userService.SendResetPasswordRequest(forgotPasswordRequest.Email, url);

        return Ok("success");
    }

    [HttpPost("sendResetPassword")]
    [AllowAnonymous]
    public async Task<IActionResult> SendResetPassword(ResetPasswordRequest resetPasswordRequest)
    {
        //var isChallengePassed = await turnstileService.VerifyTokenAsync(resetPasswordRequest.TurnstileToken);
        //if (!isChallengePassed)
        //    return Forbid();

        await userService.ResetPassword(resetPasswordRequest.Token, resetPasswordRequest.NewPassword);

        return Ok("success");
    }
}
