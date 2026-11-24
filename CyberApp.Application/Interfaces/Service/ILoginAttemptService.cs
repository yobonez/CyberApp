using CyberApp.ApplicationService.Models;
using CyberApp.Domain.Entities.Identity;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface ILoginAttemptService
{
    Task<TimeSpan?> GetIpBlockRemainingAsync(string ip);

    Task<bool> RegisterIpFailureAsync(string ip);

    Task<TimeSpan?> GetLockRemainingAsync(string loginKey, ApplicationUser? user);

    Task<LockoutResult> RegisterFailureAsync(string loginKey, ApplicationUser? user);

    Task RegisterSuccessAsync(string loginKey, ApplicationUser user);

    Task UnlockAsync(ApplicationUser user);
}