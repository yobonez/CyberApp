using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Shared.Claims;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CyberApp.API.Controllers
{
    /// <summary>Account management and runtime security settings. Administrator role only.</summary>
    [Authorize(Roles = RoleNames.Administrator)]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController(
        IUserAdministrationService administration,
        IIdentityService identityService,
        ISecuritySettingsService securitySettings,
        IOptions<PublicUrlOptions> publicUrl) : ControllerBase
    {
        private string ActorId =>
            User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedException("Authentication is required.");

        private string ActorName => User.FindFirstValue("username") ?? ActorId;

        // ------------------------------------------------------------------ original endpoints (kept)

        [HttpGet("readers")]
        public async Task<IActionResult> GetAllReaders() =>
            Ok(await identityService.GetAllRoleUsersAsync(RoleNames.Reader));

        [HttpGet("redactors")]
        public async Task<IActionResult> GetAllRedactors() =>
            Ok(await identityService.GetAllRoleUsersAsync(RoleNames.Redactor));

        [HttpPost("readers")]
        public async Task<IActionResult> AddReader(AddUserRequest request) =>
            Ok(await administration.CreateAsync(
                new AdminCreateUserRequest { UserName = request.UserName, Email = request.Email, Role = RoleNames.Reader },
                CallbackUrl()));

        [HttpPost("redactors")]
        public async Task<IActionResult> AddRedactor(AddUserRequest request) =>
            Ok(await administration.CreateAsync(
                new AdminCreateUserRequest { UserName = request.UserName, Email = request.Email, Role = RoleNames.Redactor },
                CallbackUrl()));

        // ------------------------------------------------------------------ user management

        [HttpGet("users")]
        [EndpointSummary("List all accounts (optionally filtered by name / e-mail)")]
        public async Task<ActionResult<List<AdminUserDto>>> ListUsers([FromQuery] string? search) =>
            Ok(await administration.ListAsync(search));

        [HttpGet("users/{id}")]
        public async Task<ActionResult<AdminUserDto>> GetUser(string id) => Ok(await administration.GetAsync(id));

        [HttpPost("users")]
        [EndpointSummary("Create an account with a one-time password (sent by e-mail, valid 24 h)")]
        public async Task<ActionResult<AdminUserDto>> CreateUser(AdminCreateUserRequest request) =>
            Ok(await administration.CreateAsync(request, CallbackUrl()));

        [HttpPut("users/{id}")]
        [EndpointSummary("Edit user name, e-mail and role")]
        public async Task<ActionResult<AdminUserDto>> UpdateUser(string id, AdminUpdateUserRequest request) =>
            Ok(await administration.UpdateAsync(id, request, ActorId));

        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            await administration.DeleteAsync(id, ActorId);
            return NoContent();
        }

        [HttpPost("users/{id}/block")]
        public async Task<IActionResult> BlockUser(string id)
        {
            await administration.BlockAsync(id, ActorId);
            return NoContent();
        }

        [HttpPost("users/{id}/unblock")]
        [EndpointSummary("Unblock an account and clear its failed-login lock")]
        public async Task<IActionResult> UnblockUser(string id)
        {
            await administration.UnblockAsync(id, ActorId);
            return NoContent();
        }

        [HttpPost("users/{id}/reset-password")]
        [EndpointSummary("Issue a new one-time password (e-mailed to the user)")]
        public async Task<IActionResult> ResetPassword(string id)
        {
            await administration.ResetPasswordAsync(id, ActorId);
            return NoContent();
        }

        [HttpPost("users/{id}/reset-two-factor")]
        public async Task<IActionResult> ResetTwoFactor(string id)
        {
            await administration.ResetTwoFactorAsync(id, ActorId);
            return NoContent();
        }

        // ------------------------------------------------------------------ runtime security settings

        [HttpGet("settings")]
        public async Task<ActionResult<SecuritySettingsDto>> GetSettings() => Ok(await securitySettings.GetAsync());

        [HttpPut("settings")]
        [EndpointSummary("Change sequence validator switch, password validity (days), inactivity timeout and failed-login limit")]
        public async Task<ActionResult<SecuritySettingsDto>> UpdateSettings(UpdateSecuritySettingsRequest request) =>
            Ok(await securitySettings.UpdateAsync(request, ActorName));

        private string CallbackUrl()
        {
            var configured = publicUrl.Value.BaseUrl;
            if (!string.IsNullOrWhiteSpace(configured))
                return $"{configured.TrimEnd('/')}/verifyEmail";

            var uri = new Uri(Request.GetDisplayUrl());
            return $"{uri.Scheme}://{uri.Authority}/verifyEmail";
        }
    }
}
