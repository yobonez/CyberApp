using CyberApp.ApplicationService.DTO;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Interfaces.Service;

public interface IIdentityService
{
    Task<bool> UserExistByIdAsync(string id);
    Task<bool> UserExistByNameAsync(string username); 
    Task<bool> UserExistByEmailAsync(string email);
    public Task<string> CreateUserAsync(CreateUserDto createUserDto, string password, bool byAdmin = false);
    public Task AddUserToRoleAsync(string username, string role);
    Task<string> LoginAsync(string email, string password);
    Task SendForgotPasswordRequestAsync(ForgotPasswordDto forgotPasswordDto);
    Task<string> ResetPasswordAsync(ResetPasswordDto resetPasswordDto);
    Task<string> VerifyEmailAsync(string email, string token);
    //Task<OwnerDto> GetOwnerById(string id);
    //Task<IEnumerable<TeacherDto>> GetAllTeachers();
    Task<string> GetUserRole(string id);
    Task ChangeUserPassword(string email, string oldPassword, string newPassword);
    Task<UserDto?> GetUserByEmail(string email);
    Task<List<UserDto>> GetAllRoleUsersAsync(string roleName);
}
