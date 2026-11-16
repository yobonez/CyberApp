using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Techniak.API.Controllers
{
    [Authorize(Roles = "Administrator")]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IIdentityService _identityService;

        public AdminController(IUserService userService, IIdentityService identityService)
        {
            _userService = userService;
            _identityService = identityService;
        }

        [HttpGet("readers")]
        public async Task<IActionResult> GetAllReaders()
        {
            var users = await _identityService.GetAllRoleUsersAsync("Reader");
            return Ok(users);
        }

        [HttpGet("redactors")]
        public async Task<IActionResult> GetAllRedactors()
        {
            var users = await _identityService.GetAllRoleUsersAsync("Redactor");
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

            await _userService.CreateAsync(createUserDto, request.Password);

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

            await _userService.CreateAsync(createUserDto, request.Password, "Redactor");

            return Ok(createUserDto);
        }
    }
}
