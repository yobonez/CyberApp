using CyberApp.ApplicationService.Helpers;
using CyberApp.ApplicationService.Interfaces.Repository;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Domain.Entities;
using CyberApp.Shared.DTO;

namespace CyberApp.ApplicationService.Services;

public class ArticleService(
    IArticleRepository articleRepository,
    ITagRepository tagRepository,
    IUnitOfWork unitOfWork,
    IHoneytokenService honeytokens) : IArticleService
{
    // ==========================================
    // READER USE CASES
    // ==========================================

    public async Task<List<ArticleSummaryDto>> GetPublishedFeedAsync(
        string? categorySlug,
        string? tagSlug,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var articles = await articleRepository.GetPublishedFeedAsync(categorySlug, tagSlug, page, pageSize);
        return articles.Select(MapToSummaryDto).ToList();
    }

    public async Task<ArticleDetailDto?> GetBySlugAsync(string slug)
    {
        var article = await articleRepository.GetPublishedBySlugWithDetailsAsync(slug);
        if (article is null)
            return null;

        // The trap article is served on purpose (bait), but opening it is an incident.
        if (article.IsHoneytoken)
            await honeytokens.OnArticleAccessedAsync(article);

        return MapToDetailDto(article);
    }

    // ==========================================
    // REDACTOR USE CASES
    // ==========================================

    public async Task<ArticleDetailDto?> GetByIdAsync(int id)
    {
        var article = await articleRepository.GetByIdWithDetailsAsync(id);
        if (article is null)
            return null;

        if (article.IsHoneytoken)
            await honeytokens.OnArticleAccessedAsync(article);

        return MapToDetailDto(article);
    }

    public async Task<List<ArticleSummaryDto>> GetMyArticlesAsync(string authorId)
    {
        var articles = await articleRepository.GetByAuthorWithCategoryAsync(authorId);
        return articles.Select(MapToSummaryDto).ToList();
    }

    public async Task<ArticleDetailDto> CreateArticleAsync(CreateArticleDto dto)
    {
        var uniqueSlug = await GenerateUniqueArticleSlugAsync(dto.Title);

        var article = new Article
        {
            Title = dto.Title.Trim(),
            Slug = uniqueSlug,
            Summary = dto.Summary?.Trim(),
            Content = dto.Content,
            CategoryId = dto.CategoryId,
            AuthorId = dto.AuthorId,
            Status = ArticleStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await SyncTagsAsync(article, dto.Tags);

        await articleRepository.AddAsync(article);
        await unitOfWork.SaveChangesAsync();

        // Reload with Category & Author navigation properties populated
        var created = await articleRepository.GetByIdWithDetailsAsync(article.Id);
        return MapToDetailDto(created!);
    }

    public async Task<ArticleDetailDto?> UpdateArticleAsync(UpdateArticleDto dto)
    {
        var article = await articleRepository.GetByIdWithDetailsAsync(dto.Id);
        if (article is null)
            return null;

        if (!string.Equals(article.Title, dto.Title.Trim(), StringComparison.Ordinal))
        {
            article.Title = dto.Title.Trim();
            article.Slug = await GenerateUniqueArticleSlugAsync(article.Title, excludeArticleId: article.Id);
        }

        article.Summary = dto.Summary?.Trim();
        article.Content = dto.Content;
        article.CategoryId = dto.CategoryId;
        article.UpdatedAt = DateTime.UtcNow;

        if (dto.PublishNow && article.Status != ArticleStatus.Published)
        {
            article.Status = ArticleStatus.Published;
            article.PublishedAt ??= DateTime.UtcNow;
        }
        else if (!dto.PublishNow && article.Status == ArticleStatus.Published)
        {
            article.Status = ArticleStatus.Draft;
        }

        await SyncTagsAsync(article, dto.Tags);

        articleRepository.Update(article);
        await unitOfWork.SaveChangesAsync();

        // Re-fetch in case CategoryId changed so Category.Name reflects the new category
        var updated = await articleRepository.GetByIdWithDetailsAsync(article.Id);
        return MapToDetailDto(updated!);
    }

    public async Task<bool> DeleteArticleAsync(int id)
    {
        var article = await articleRepository.GetByIdAsync(id);
        if (article is null)
            return false;

        articleRepository.Delete(article);
        await unitOfWork.SaveChangesAsync();
        return true;
    }

    // ==========================================
    // PRIVATE HELPERS & MAPPERS
    // ==========================================

    private async Task<string> GenerateUniqueArticleSlugAsync(string title, int? excludeArticleId = null)
    {
        var baseSlug = SlugHelper.GenerateSlug(title);
        var candidate = baseSlug;
        var counter = 2;

        while (await articleRepository.SlugExistsAsync(candidate, excludeArticleId))
        {
            candidate = $"{baseSlug}-{counter++}";
        }

        return candidate;
    }

    private async Task SyncTagsAsync(Article article, IEnumerable<string> rawTagNames)
    {
        var desiredTags = rawTagNames
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => new { Name = t.Trim(), Slug = SlugHelper.GenerateSlug(t) })
            .DistinctBy(t => t.Slug)
            .ToList();

        if (desiredTags.Count == 0)
        {
            article.Tags.Clear();
            return;
        }

        var desiredSlugs = desiredTags.Select(t => t.Slug).ToList();
        var existingTags = await tagRepository.GetBySlugsAsync(desiredSlugs);
        var existingBySlug = existingTags.ToDictionary(t => t.Slug);

        article.Tags.Clear();

        foreach (var desired in desiredTags)
        {
            if (existingBySlug.TryGetValue(desired.Slug, out var existingTag))
            {
                article.Tags.Add(existingTag);
            }
            else
            {
                var newTag = new Tag { Name = desired.Name, Slug = desired.Slug };
                await tagRepository.AddAsync(newTag);
                article.Tags.Add(newTag);
            }
        }
    }

    private static ArticleSummaryDto MapToSummaryDto(Article a) => new(
        a.Id,
        a.Title,
        a.Slug,
        a.Summary,
        a.Category?.Name ?? "Uncategorized",
        a.Author?.UserName ?? "Unknown",
        a.PublishedAt);

    private static ArticleDetailDto MapToDetailDto(Article a) => new(
        a.Id,
        a.Title,
        a.Slug,
        a.Summary,
        a.Content,
        a.Status.ToString(),
        a.CategoryId,
        a.Category?.Name ?? "Uncategorized",
        a.AuthorId,
        a.Author?.UserName ?? "Unknown",
        a.PublishedAt,
        a.Tags.Select(t => t.Name).ToList());
}