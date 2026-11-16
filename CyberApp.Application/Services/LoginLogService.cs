using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Mappers;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Services;

public class LoginLogService(ILoginLogRepository loginLogRepository, IUnitOfWork unitOfWork) : ILoginLogService
{
    public async Task<List<LoginLogDto>?> GetLoginAttempts(GetLastLoginAttemptsDto dto)
    {
        var attempts = await loginLogRepository.GetLoginAttempts(dto.Username, dto.FromIndex, dto.Amount);
        return attempts?.ToListDto();
    }

    public async Task RegisterLoginAttempt(LoginLogDto dto)
    {
        var attemptEntity = dto.ToEntity();
        await loginLogRepository.AddAsync(attemptEntity);
        await unitOfWork.SaveChangesAsync();
    }
}
