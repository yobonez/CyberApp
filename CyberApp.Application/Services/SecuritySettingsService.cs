using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Domain.Entities;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;
using Microsoft.Extensions.Caching.Memory;

namespace CyberApp.ApplicationService.Services;

/// <summary>
/// Runtime policy switches an API administrator controls (sequence validator, password validity, inactivity timeout,
/// login attempt limit). Read on every login / password check, so they are cached briefly and invalidated on update.
/// </summary>
public sealed class SecuritySettingsService(
    ISecuritySettingsRepository repository,
    IUnitOfWork unitOfWork,
    IMemoryCache cache,
    IAuditLogService audit) : ISecuritySettingsService
{
    private const string CacheKey = "security-settings";

    public async Task<SecuritySettingsDto> GetAsync()
    {
        if (cache.TryGetValue(CacheKey, out SecuritySettingsDto? cached) && cached is not null)
            return cached;

        var entity = await LoadOrCreateAsync();
        var dto = ToDto(entity);
        cache.Set(CacheKey, dto, TimeSpan.FromSeconds(30));
        return dto;
    }

    public async Task<SecuritySettingsDto> UpdateAsync(UpdateSecuritySettingsRequest request, string actor)
    {
        var entity = await LoadOrCreateAsync();
        var before = ToDto(entity);

        entity.SequenceValidatorEnabled = request.SequenceValidatorEnabled;
        entity.PasswordValidityDays = request.PasswordValidityDays;
        entity.InactivityTimeoutMinutes = request.InactivityTimeoutMinutes;
        entity.MaxFailedLoginAttempts = request.MaxFailedLoginAttempts;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = actor;

        repository.Update(entity);
        await unitOfWork.SaveChangesAsync();
        cache.Remove(CacheKey);

        var after = ToDto(entity);
        await audit.LogAsync(AuditActions.SettingsChanged, AuditResult.Success, Diff(before, after), actor);
        cache.Set(CacheKey, after, TimeSpan.FromSeconds(30));
        return after;
    }

    private async Task<SecuritySettings> LoadOrCreateAsync()
    {
        var entity = await repository.GetAsync();
        if (entity is not null)
            return entity;

        try
        {
            entity = new SecuritySettings();
            await repository.AddAsync(entity);
            await unitOfWork.SaveChangesAsync();
            return entity;
        }
        catch (Exception)
        {
            // Another request created the singleton row first; read it.
            return await repository.GetAsync() ?? throw new InvalidOperationException("Security settings row is missing.");
        }
    }

    private static SecuritySettingsDto ToDto(SecuritySettings s) => new()
    {
        SequenceValidatorEnabled = s.SequenceValidatorEnabled,
        PasswordValidityDays = s.PasswordValidityDays,
        InactivityTimeoutMinutes = s.InactivityTimeoutMinutes,
        MaxFailedLoginAttempts = s.MaxFailedLoginAttempts
    };

    private static string Diff(SecuritySettingsDto a, SecuritySettingsDto b)
    {
        var changes = new List<string>();
        if (a.SequenceValidatorEnabled != b.SequenceValidatorEnabled)
            changes.Add($"SequenceValidator {OnOff(a.SequenceValidatorEnabled)}->{OnOff(b.SequenceValidatorEnabled)}");
        if (a.PasswordValidityDays != b.PasswordValidityDays)
            changes.Add($"PasswordValidityDays {a.PasswordValidityDays}->{b.PasswordValidityDays}");
        if (a.InactivityTimeoutMinutes != b.InactivityTimeoutMinutes)
            changes.Add($"InactivityTimeoutMinutes {a.InactivityTimeoutMinutes}->{b.InactivityTimeoutMinutes}");
        if (a.MaxFailedLoginAttempts != b.MaxFailedLoginAttempts)
            changes.Add($"MaxFailedLoginAttempts {a.MaxFailedLoginAttempts}->{b.MaxFailedLoginAttempts}");

        return changes.Count == 0 ? "Security settings saved (no change)." : "Security settings changed: " + string.Join("; ", changes) + ".";
    }

    private static string OnOff(bool value) => value ? "on" : "off";
}
