using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.Claims;
using CyberApp.Shared.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberApp.API.Controllers;

/// <summary>
/// Read-only access to the CSV audit log: browse with filters, export, verify integrity.
/// There is deliberately no endpoint that edits, deletes or disables the log. Viewing it and exporting it is
/// restricted to administrators (variant 3 has no Auditor role); export and verification are themselves logged.
/// </summary>
[Authorize(Roles = RoleNames.Administrator)]
[ApiController]
[Route("api/Admin/audit-logs")]
public class AdminAuditLogsController(IAuditLogService audit) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Browse the audit log (newest first) filtered by user, time range, action and result")]
    public async Task<ActionResult<AuditLogPageDto>> Get(
        [FromQuery] string? user,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? action,
        [FromQuery] string? result,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50) =>
        Ok(await audit.QueryAsync(new AuditLogFilter(user, from, to, action, result), page, pageSize));

    [HttpGet("export")]
    [EndpointSummary("Download the (filtered) log as CSV, including the SHA-1 column")]
    public async Task<IActionResult> Export(
        [FromQuery] string? user,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? action,
        [FromQuery] string? result)
    {
        var export = await audit.ExportAsync(new AuditLogFilter(user, from, to, action, result));
        return File(export.Content, "text/csv; charset=utf-8", export.FileName);
    }

    [HttpPost("verify")]
    [EndpointSummary("Recompute the SHA-1 of every row and check the sequence; reports which entries were tampered with")]
    public async Task<ActionResult<AuditVerificationDto>> Verify() => Ok(await audit.VerifyAsync());
}
