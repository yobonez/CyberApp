using System.ComponentModel.DataAnnotations;

namespace CyberApp.Shared.Requests;

public class AddUserRequest
{
    [Required, MaxLength(254)]
    public required string Email { get; set; }

    [Required, MaxLength(64)]
    public required string UserName { get; set; }
}
