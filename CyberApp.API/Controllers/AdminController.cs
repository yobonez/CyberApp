using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace CyberApp.API.Controllers
{
    [Authorize(Roles = "Administrator")]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController(
        IUserService userService, 
        IIdentityService identityService) : ControllerBase
    {
        [HttpGet("readers")]
        public async Task<IActionResult> GetAllReaders()
        {
            var users = await identityService.GetAllRoleUsersAsync("Reader");
            return Ok(users);
        }

        [HttpGet("redactors")]
        public async Task<IActionResult> GetAllRedactors()
        {
            var users = await identityService.GetAllRoleUsersAsync("Redactor");
            return Ok(users);
        }

        [HttpPost("readers")]
        public async Task<IActionResult> AddReader(AddUserRequest request)
        {
            Uri uri = new Uri(Request.GetDisplayUrl());

            var url = $"{uri.Scheme}://{uri.Authority}/verifyEmail";

            var createUserDto = new CreateUserDto
            {
                UserName = request.UserName,
                Email = request.Email,
                CallbackUrl = url,
            };

            await userService.CreateAsync(createUserDto, "", byAdmin: true);

            return Ok(createUserDto);
        }

        [HttpPost("redactors")]
        public async Task<IActionResult> AddRedactor(AddUserRequest request)
        {
            Uri uri = new Uri(Request.GetDisplayUrl());

            var url = $"{uri.Scheme}://{uri.Authority}/verifyEmail";

            var createUserDto = new CreateUserDto
            {
                UserName = request.UserName,
                Email = request.Email,
                CallbackUrl = url
            };

            await userService.CreateAsync(createUserDto, "", byAdmin: true, role: "Redactor");

            return Ok(createUserDto);
        }
    }
}
