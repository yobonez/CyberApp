using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Mappers;

public static class ChangePasswordMapper
{
    public static ChangePasswordDto ToDto(this ChangePasswordRequest request, string email)
    {
        return new()
        {
            Email = email,
            OldPassword = request.OldPassword,
            NewPassword = request.NewPassword
        };
    }
}
