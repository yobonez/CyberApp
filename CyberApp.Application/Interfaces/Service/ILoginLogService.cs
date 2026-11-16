
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface ILoginLogService
{
    Task<List<LoginLogDto>?> GetLoginAttempts(GetLastLoginAttemptsDto dto);
    Task RegisterLoginAttempt(LoginLogDto dto);
}