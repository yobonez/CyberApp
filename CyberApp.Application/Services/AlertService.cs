using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities;
using CyberApp.Shared.DTO;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CyberApp.ApplicationService.Services;

/// <summary>
/// Detection rules + alert delivery. An alert is (1) stored for the admin panel, (2) written to the audit log
/// and (3) forwarded to the Discord webhook.
/// </summary>
public sealed class AlertService(
    IAlertRepository repository,
    IUnitOfWork unitOfWork,
    IAuditLogService audit,
    IDiscordWebhookService discord,
    IMemoryCache cache,
    IOptions<AlertOptions> options,
    ILogger<AlertService> logger) : IAlertService
{
    public async Task RaiseAsync(AlertType type, AlertSeverity severity, string message, string? userName, string? ip)
    {
        var entity = new SecurityAlert
        {
            CreatedAt = DateTime.UtcNow,
            Type = type,
            Severity = severity,
            Message = Cut(message, 1000),
            UserName = Cut(userName, 254),
            Ip = Cut(ip, 64)
        };

        try
        {
            await repository.AddAsync(entity);
            await unitOfWork.SaveChangesAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not store security alert {Type}.", type);
        }

        await audit.LogAsync(AuditActions.Alert, AuditResult.Failure, $"[{severity}] {type}: {message}", userName ?? "system");

        // Fire and forget: a slow or failing Discord must never delay the request that raised the alert.
        _ = discord.SendAsync(ToDto(entity));
    }

    public async Task EvaluateFailedLoginAsync(string loginKey, string? ip)
    {
        var config = options.Value;
        var window = TimeSpan.FromMinutes(config.FailedLoginWindowMinutes);
        var now = DateTime.UtcNow;

        var tracker = cache.GetOrCreate($"alert:fails:{loginKey}", entry =>
        {
            entry.SlidingExpiration = window + TimeSpan.FromMinutes(1);
            return new FailureWindow();
        })!;

        int count;
        lock (tracker)
        {
            tracker.Times.RemoveAll(t => now - t > window);
            tracker.Times.Add(now);
            count = tracker.Times.Count;
        }

        if (count < config.FailedLoginThreshold)
            return;

        var firedKey = $"alert:fired:{loginKey}";
        if (cache.TryGetValue(firedKey, out _))
            return; // already alerted for this burst

        cache.Set(firedKey, true, window);
        await RaiseAsync(AlertType.BruteForce, AlertSeverity.High,
            $"{count} failed logins on account '{loginKey}' within {config.FailedLoginWindowMinutes} minutes.",
            loginKey, ip);
    }

    public async Task EvaluateSuccessfulLoginAsync(string userName, string? ip)
    {
        var config = options.Value;
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ResolveTimeZone(config.TimeZoneId));
        var start = TimeSpan.Parse(config.NightStart);
        var end = TimeSpan.Parse(config.NightEnd);

        if (!IsInNightWindow(local.TimeOfDay, start, end))
            return;

        await RaiseAsync(AlertType.NightLogin, AlertSeverity.Medium,
            $"User '{userName}' logged in at {local:HH:mm} local time (night window {config.NightStart}-{config.NightEnd}).",
            userName, ip);
    }

    public async Task<List<AlertDto>> GetAlertsAsync(bool onlyUnacknowledged, int take)
    {
        var alerts = await repository.GetRecentAsync(onlyUnacknowledged, Math.Clamp(take, 1, 200));
        return alerts.Select(ToDto).ToList();
    }

    public async Task AcknowledgeAsync(int id, string actor)
    {
        var alert = await repository.GetByIdAsync(id)
            ?? throw new Exceptions.NotFoundException("Alert not found.");

        if (alert.IsAcknowledged)
            return;

        alert.IsAcknowledged = true;
        alert.AcknowledgedBy = actor;
        alert.AcknowledgedAt = DateTime.UtcNow;
        repository.Update(alert);
        await unitOfWork.SaveChangesAsync();

        await audit.LogAsync(AuditActions.AlertAcknowledged, AuditResult.Success,
            $"Alert #{id} ({alert.Type}) acknowledged.", actor);
    }

    /// <summary>True when <paramref name="time"/> is inside [start, end), also for windows that wrap midnight (22:00-06:00).</summary>
    public static bool IsInNightWindow(TimeSpan time, TimeSpan start, TimeSpan end) =>
        start <= end
            ? time >= start && time < end
            : time >= start || time < end;

    private static TimeZoneInfo ResolveTimeZone(string id)
    {
        foreach (var candidate in new[] { id, "Central European Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(candidate);
            }
            catch (Exception)
            {
                // try the next candidate
            }
        }

        return TimeZoneInfo.Local;
    }

    private static AlertDto ToDto(SecurityAlert a) => new()
    {
        Id = a.Id,
        CreatedAtUtc = DateTime.SpecifyKind(a.CreatedAt, DateTimeKind.Utc),
        Type = a.Type.ToString(),
        Severity = a.Severity.ToString(),
        Message = a.Message,
        UserName = a.UserName,
        Ip = a.Ip,
        IsAcknowledged = a.IsAcknowledged,
        AcknowledgedBy = a.AcknowledgedBy,
        AcknowledgedAtUtc = a.AcknowledgedAt is null ? null : DateTime.SpecifyKind(a.AcknowledgedAt.Value, DateTimeKind.Utc)
    };

    private static string? Cut(string? value, int max) =>
        value is null ? null : value.Length <= max ? value : value[..max];

    private sealed class FailureWindow
    {
        public List<DateTime> Times { get; } = [];
    }
}
