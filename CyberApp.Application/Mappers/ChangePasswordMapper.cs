using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;

namespace CyberApp.ApplicationService.Mappers;

public static class ChangePasswordMapper
{
    public static ChangePasswordDto ToDto(this ChangePasswordRequest request, string userId)
    {
        bool success = Int32.TryParse(userId, out int id);
        if (!success) throw new ArgumentException("Invalid UserId format");

        return new()
        {
            UserId = id,
            OldPassword = request.OldPassword,
            NewPassword = request.NewPassword
        };
    }
}
