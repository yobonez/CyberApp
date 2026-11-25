using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.Claims;
using CyberApp.Shared.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CyberApp.API.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
[ApiController]
[Route("api/Admin/alerts")]
public class AdminAlertsController(IAlertService alerts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AlertDto>>> Get([FromQuery] bool onlyUnacknowledged = false, [FromQuery] int take = 50) =>
        Ok(await alerts.GetAlertsAsync(onlyUnacknowledged, take));

    [HttpPost("{id:int}/acknowledge")]
    public async Task<IActionResult> Acknowledge(int id)
    {
        await alerts.AcknowledgeAsync(id, User.FindFirstValue("username") ?? "admin");
        return NoContent();
    }
}