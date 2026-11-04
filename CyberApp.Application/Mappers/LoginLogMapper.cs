
using CyberApp.Domain;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Enums;

namespace CyberApp.Application.Mappers;

public static class LoginLogMapper
{
    public static LoginLogDto ToDto(this Login entity)
    {
        return new()
        {
            Date = entity.Date,
            Time = entity.Hour,
            Ip = entity.Ip,
            Host = entity.Host,
            AttemptResult = entity.Result ? LoginAttempt.Succeeded : LoginAttempt.Failed,
            Username = entity.Username,
        };
    }

    public static List<LoginLogDto> ToListDto(this List<Login> entities)
    {
        return entities.Select(ToDto).ToList();
    }

    public static Login ToEntity(this LoginLogDto dto)
    {
        return new()
        {
            Date = dto.Date,
            Hour = dto.Time,
            Ip = dto.Ip,
            Host = dto.Host,
            Result = dto.AttemptResult == LoginAttempt.Succeeded ?
                            LoginAttempt.Succeeded.ToString("d") : LoginAttempt.Failed.ToString("d"),
            Username = dto.Username
        };
    }
}
