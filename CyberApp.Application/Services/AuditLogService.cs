using System.Net;
using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Shared.DTO;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberApp.ApplicationService.Services;

/// <summary>
/// Request-scoped facade over the CSV audit store: supplies who / from where, resolves the host name
/// and makes sure logging never breaks the operation being logged.
/// </summary>
public sealed class AuditLogService(
    IAuditLogStore store,
    IClientAuditContext client,
    IMemoryCache cache,
    IOptions<AuditLogOptions> options,
    ILogger<AuditLogService> logger) : IAuditLogService
{
    public async Task LogAsync(string action, AuditResult result, string description, string? user = null)
    {
        try
        {
            var host = await ResolveHostAsync(client.Ip);
            var record = new AuditRecord(
                DateTime.UtcNow,
                user ?? client.UserName ?? "anonymous",
                client.Ip,
                host,
                action,
                description,
                ToText(result));

            await store.AppendAsync(record);
        }
        catch (Exception exception)
        {
            // The audit log must not take the application down, but a lost entry is a serious event.
            logger.LogCritical(exception, "Could not write audit log entry {Action}.", action);
        }
    }

    public Task<AuditLogPageDto> QueryAsync(AuditLogFilter filter, int page, int pageSize) =>
        store.QueryAsync(filter, Math.Max(1, page), Math.Clamp(pageSize, 1, 200));

    public async Task<AuditExport> ExportAsync(AuditLogFilter filter)
    {
        var (content, rows) = await store.ExportAsync(filter);
        await LogAsync(AuditActions.AuditExport, AuditResult.Success,
            $"Audit log exported: {rows} row(s); filter: {Describe(filter)}.");

        return new AuditExport($"audit-export-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv", content, rows);
    }

    public async Task<AuditVerificationDto> VerifyAsync()
    {
        var verification = await store.VerifyAsync();

        if (verification.IsIntact)
        {
            await LogAsync(AuditActions.AuditVerify, AuditResult.Success,
                $"Audit log verification passed: {verification.TotalRows} row(s) intact.");
        }
        else
        {
            var first = verification.Findings[0];
            await LogAsync(AuditActions.AuditVerify, AuditResult.Failure,
                $"Audit log verification FAILED: {verification.Findings.Count} finding(s); first: {first.Kind} at line {first.Line}.");
        }

        return verification;
    }

    private async Task<string> ResolveHostAsync(string ip)
    {
        if (!options.Value.ResolveHostnames || string.IsNullOrWhiteSpace(ip) || ip == "unknown")
            return "";

        if (IPAddress.TryParse(ip, out var address) && IPAddress.IsLoopback(address))
            return "localhost";

        var cacheKey = $"rdns:{ip}";
        if (cache.TryGetValue(cacheKey, out string? cached))
            return cached ?? "";

        var host = "";
        try
        {
            var entry = await Dns.GetHostEntryAsync(ip).WaitAsync(TimeSpan.FromMilliseconds(750));
            host = entry.HostName;
        }
        catch (Exception)
        {
            // Unresolvable, timed out or blocked: the IP alone is enough.
        }

        cache.Set(cacheKey, host, TimeSpan.FromHours(1));
        return host;
    }

    private static string ToText(AuditResult result) => result switch
    {
        AuditResult.Success => "SUCCESS",
        AuditResult.Denied => "DENIED",
        _ => "FAILURE"
    };

    private static string Describe(AuditLogFilter f)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(f.User)) parts.Add($"user={f.User}");
        if (f.FromUtc is not null) parts.Add($"from={f.FromUtc:O}");
        if (f.ToUtc is not null) parts.Add($"to={f.ToUtc:O}");
        if (!string.IsNullOrWhiteSpace(f.Action)) parts.Add($"action={f.Action}");
        if (!string.IsNullOrWhiteSpace(f.Result)) parts.Add($"result={f.Result}");
        return parts.Count == 0 ? "none" : string.Join(", ", parts);
    }
}
