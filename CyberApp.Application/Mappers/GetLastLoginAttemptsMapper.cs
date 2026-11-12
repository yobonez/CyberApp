using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Mappers;

public static class GetLastLoginAttemptsMapper
{
    public static GetLastLoginAttemptsDto ToDto(this GetLastLoginAttemptsRequest request, string username)
    {
        return new()
        {
            Username = username,
            FromIndex = request.FromIndex,
            Amount = request.Amount
        };
    }
}
