using CyberApp.ApplicationService.DTO;
using CyberApp.ApplicationService.Exceptions;
using CyberApp.ApplicationService.Helpers;
using CyberApp.ApplicationService.Interfaces;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Domain.Entities;
using CyberApp.Shared.Claims;
using Microsoft.AspNetCore.Identity;

namespace CyberApp.Infrastructure.Persistence;

/// <summary>
/// Development seed data: roles, the three basic accounts, categories, tags, articles written by the redactor /
/// admin, the default security settings and the honeytokens (trap account + trap article). Idempotent.
/// </summary>
public class Seeder(
    IUserService userService,
    IUnitOfWork unitOfWork,
    IIdentityService identityService,
    RoleManager<IdentityRole> roleManager,
    ICategoryRepository categoryRepository,
    ITagRepository tagRepository,
    IArticleRepository articleRepository,
    IHoneytokenService honeytokens,
    ISecuritySettingsService securitySettings) : ISeeder
{
    private const string ReaderEmail = "karol@test.pl";
    private const string RedactorEmail = "redaktor@test.pl";
    private const string AdminEmail = "admin@test.pl";

    public async Task Seed()
    {
        unitOfWork.MigrateDbIfItHasPendingMigrations();

        await SeedRolesAsync();
        await securitySettings.GetAsync(); // creates the default settings row if missing
        await SeedUsersAsync();
        await SeedCategoriesAndTagsAsync();
        await SeedArticlesAsync();
        await honeytokens.PlantAsync();
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    private async Task SeedUsersAsync()
    {
        await EnsureUserAsync(ReaderEmail, "karolwojtyla2137", "!Haselko200100300700", RoleNames.Reader);
        await EnsureUserAsync(RedactorEmail, "jan.kowalski", "!Maselko200100300700", RoleNames.Redactor);
        await EnsureUserAsync(AdminEmail, "admin.adminowski", "!HasMaselko200100300700", RoleNames.Administrator);

        // The seeded administrator is the fixed ADMIN account (cannot be deleted, blocked or demoted).
        var admin = await identityService.FindByEmailAsync(AdminEmail);
        if (admin is { IsSystemAccount: false })
        {
            admin.IsSystemAccount = true;
            await identityService.SaveAsync(admin);
        }
    }

    private async Task EnsureUserAsync(string email, string userName, string password, string role)
    {
        if (!await identityService.UserExistByNameAsync(userName) && !await identityService.UserExistByEmailAsync(email))
        {
            try
            {
                await userService.CreateAsync(new CreateUserDto
                {
                    Email = email,
                    UserName = userName,
                    CallbackUrl = "https://localhost:7081/api/Auth/verifyEmail"
                }, password, role);
            }
            catch (ValidationException exception)
            {
                // Make a rejected seed password obvious instead of failing with a bare "validation errors occurred".
                var details = string.Join(" | ", exception.Errors.Select(e => $"{e.Key}: {string.Join(" ", e.Value)}"));
                throw new InvalidOperationException($"Seeding user '{userName}' failed the password/user policy: {details}", exception);
            }
        }

        // Accounts created before the password-validity feature existed get a start date.
        var user = await identityService.FindByEmailAsync(email);
        if (user is { PasswordChangedAt: null })
        {
            user.PasswordChangedAt = DateTimeOffset.UtcNow;
            await identityService.SaveAsync(user);
        }
    }

    private async Task SeedCategoriesAndTagsAsync()
    {
        foreach (var name in new[] { "Security", "Privacy", "Networks", "Web Development" })
        {
            var slug = SlugHelper.GenerateSlug(name);
            if (await categoryRepository.GetBySlugAsync(slug) is null)
                await categoryRepository.AddAsync(new Category { Name = name, Slug = slug });
        }

        foreach (var name in new[] { "OWASP", "Passwords", "MFA", "Logging", "Honeytokens", "AppSec" })
        {
            var slug = SlugHelper.GenerateSlug(name);
            if ((await tagRepository.GetBySlugsAsync([slug])).Count == 0)
                await tagRepository.AddAsync(new Tag { Name = name, Slug = slug });
        }

        await unitOfWork.SaveChangesAsync();
    }

    private async Task SeedArticlesAsync()
    {
        var redactor = await identityService.FindByEmailAsync(RedactorEmail);
        var admin = await identityService.FindByEmailAsync(AdminEmail);
        if (redactor is null || admin is null)
            return;

        var categories = (await categoryRepository.GetAllOrderedAsync()).ToDictionary(c => c.Slug);
        var now = DateTime.UtcNow;

        var seeds = new[]
        {
            new ArticleSeed("Why passwords should be long, not complex", "Length beats composition rules.",
                "NIST SP 800-63B recommends accepting long passphrases, screening them against lists of breached and commonly used passwords, " +
                "and not forcing periodic changes or arbitrary composition rules. A 15-character passphrase is far harder to guess than 'P@ssw0rd1!'.",
                "security", ["Passwords", "OWASP"], redactor.Id, true, 6),
            new ArticleSeed("Argon2id: storing passwords the right way", "Slow, salted, memory-hard hashing.",
                "Fast hashes such as SHA-256 let an attacker try billions of guesses per second. Argon2id is deliberately slow and memory-hard, " +
                "and every password gets its own random salt, so identical passwords produce different hashes.",
                "security", ["Passwords", "AppSec"], redactor.Id, true, 5),
            new ArticleSeed("TOTP two-factor authentication in five minutes", "How authenticator apps work.",
                "A time-based one-time password is derived from a shared secret and the current 30-second time step (RFC 6238). " +
                "The server only needs the secret, the clock and a small tolerance window; replaying a used code must be rejected.",
                "security", ["MFA"], redactor.Id, true, 4),
            new ArticleSeed("What a good audit log records", "Who, what, when, from where, with what result.",
                "Log successful and failed logins, lockouts, role changes and access denials. Never log passwords or tokens, " +
                "sanitise user input against log injection, and protect the log's integrity - for instance with a hash per entry.",
                "web-development", ["Logging", "OWASP"], admin.Id, true, 3),
            new ArticleSeed("Honeytokens: alarms with no false positives", "A resource nobody should touch.",
                "A decoy account, document or API key that no legitimate user ever uses turns every access into a strong signal. " +
                "Services such as Canarytokens generate them and notify you the moment they are used.",
                "privacy", ["Honeytokens", "AppSec"], admin.Id, true, 2),
            new ArticleSeed("Draft: rate limiting login endpoints", "Work in progress.",
                "Per-account lockout stops brute force, a per-IP limit stops password spraying, and CAPTCHA raises the cost of automation.",
                "networks", ["AppSec"], redactor.Id, false, 0)
        };

        foreach (var seed in seeds)
        {
            var slug = SlugHelper.GenerateSlug(seed.Title);
            if (await articleRepository.SlugExistsAsync(slug) || !categories.TryGetValue(seed.CategorySlug, out var category))
                continue;

            var tags = await tagRepository.GetBySlugsAsync(seed.Tags.Select(SlugHelper.GenerateSlug).ToList());

            await articleRepository.AddAsync(new Article
            {
                Title = seed.Title,
                Slug = slug,
                Summary = seed.Summary,
                Content = seed.Content,
                CategoryId = category.Id,
                AuthorId = seed.AuthorId,
                Status = seed.Published ? ArticleStatus.Published : ArticleStatus.Draft,
                PublishedAt = seed.Published ? now.AddDays(-seed.DaysAgo) : null,
                CreatedAt = now.AddDays(-seed.DaysAgo - 1),
                UpdatedAt = now.AddDays(-seed.DaysAgo),
                Tags = tags
            });
        }

        await unitOfWork.SaveChangesAsync();
    }

    private sealed record ArticleSeed(
        string Title, string Summary, string Content, string CategorySlug, string[] Tags, string AuthorId, bool Published, int DaysAgo);
}