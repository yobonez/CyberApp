using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Interfaces;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using Microsoft.AspNetCore.Identity;

namespace CyberApp.Infrastructure.Persistence;

public class Seeder(IUserService userService,
    IUnitOfWork unitOfWork,
    IIdentityService identityService,
    RoleManager<IdentityRole> roleManager) : ISeeder
{
    public async Task Seed()
    {
        unitOfWork.MigrateDbIfItHasPendingMigrations();

        await SeedRolesAsync();
        await SeedUsersAsync();
    }

    private async Task SeedRolesAsync()
    {
        var roles = new[] { "Redactor", "Reader", "Administrator" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private async Task SeedUsersAsync()
    {
        var someReader = new CreateUserDto
        {
            Email = "karol@test.pl",
            UserName = "karolwojtyla2137",
            CallbackUrl = "https://localhost:7081/verifyEmail"
        };

        var someRedactor = new CreateUserDto
        {
            Email = "redaktor@test.pl",
            UserName = "jan.kowalski",
            CallbackUrl = "https://localhost:7081/verifyEmail"
        };

        var someAdmin = new CreateUserDto
        {
            Email = "admin@test.pl",
            UserName = "admin.adminowski",
            CallbackUrl = "https://localhost:7081/verifyEmail"
        };

        if (!await identityService.UserExistByNameAsync(someReader.UserName) &&
            !await identityService.UserExistByEmailAsync(someReader.Email))
        {
            await userService.CreateAsync(someReader, password: "!Haselko200100300700");
        }

        if (!await identityService.UserExistByNameAsync(someRedactor.UserName) &&
            !await identityService.UserExistByEmailAsync(someRedactor.Email))
        {
            await userService.CreateAsync(someRedactor, password: "!Maselko200100300700", "Redactor");
        }

        if (!await identityService.UserExistByNameAsync(someAdmin.UserName) &&
            !await identityService.UserExistByEmailAsync(someAdmin.Email))
        {
            await userService.CreateAsync(someAdmin, password: "!Admin200100300700", "Administrator");
        }
    }
}