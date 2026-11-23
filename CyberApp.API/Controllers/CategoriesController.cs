using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.Claims;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController(ICategoryService categories) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<CategoryDto>>> GetAll() => Ok(await categories.GetAllAsync());

    [HttpPost]
    [Authorize(Roles = RoleNames.Administrator)]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryRequest request) =>
        Ok(await categories.CreateAsync(request));

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Administrator)]
    public async Task<ActionResult<CategoryDto>> Rename(int id, CreateCategoryRequest request) =>
        Ok(await categories.RenameAsync(id, request));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Administrator)]
    public async Task<IActionResult> Delete(int id)
    {
        await categories.DeleteAsync(id);
        return NoContent();
    }
}
