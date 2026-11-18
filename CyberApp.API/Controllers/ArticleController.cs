using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Shared.DTO;
using CyberApp.Shared.Requests;
using CyberApp.ApplicationService.Mappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace CyberApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ArticlesController(
    IArticleService articleService,
    IAuthorizationService authorizationService) : ControllerBase
{
    // ==========================================
    // READER ENDPOINTS (Public / Authenticated)
    // ==========================================

    [HttpGet]
    [AllowAnonymous]
    [EndpointSummary("Get published articles feed")]
    public async Task<Ok<List<ArticleSummaryDto>>> GetFeed(
        [FromQuery] string? category,
        [FromQuery] string? tag,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var articles = await articleService.GetPublishedFeedAsync(category, tag, page, pageSize);
        return TypedResults.Ok(articles);
    }

    [HttpGet("{slug}", Name = nameof(GetBySlug))]
    [AllowAnonymous]
    [EndpointSummary("Read a single published article by slug")]
    public async Task<Results<Ok<ArticleDetailDto>, NotFound>> GetBySlug(string slug)
    {
        var article = await articleService.GetBySlugAsync(slug);
        return article is null ? TypedResults.NotFound() : TypedResults.Ok(article);
    }

    [HttpGet("manage/{id:int}")]
    [Authorize(Roles = "Redactor,Administrator")]
    [EndpointSummary("Get an article owned by the current redactor for editing")]
    public async Task<Results<Ok<ArticleDetailDto>, NotFound, ForbidHttpResult>> GetForManagement(int id)
    {
        var article = await articleService.GetByIdAsync(id);
        if (article is null)
            return TypedResults.NotFound();

        var authResult = await authorizationService.AuthorizeAsync(User, article, "CanEditArticle");
        return authResult.Succeeded ? TypedResults.Ok(article) : TypedResults.Forbid();
    }

    // ==========================================
    // REDACTOR ENDPOINTS
    // ==========================================

    [HttpGet("mine")]
    [Authorize(Roles = "Redactor,Administrator")]
    [EndpointSummary("List all articles written by the current redactor")]
    public async Task<Ok<List<ArticleSummaryDto>>> GetMyArticles()
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub)!;
        var articles = await articleService.GetMyArticlesAsync(userId);

        return TypedResults.Ok(articles);
    }

    [HttpPost]
    [Authorize(Roles = "Redactor,Administrator")]
    [EndpointSummary("Create a new article draft")]
    public async Task<CreatedAtRoute<ArticleDetailDto>> Create([FromBody] CreateArticleRequest request)
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub)!;
        var created = await articleService.CreateArticleAsync(request.ToDto(userId));

        return TypedResults.CreatedAtRoute(created, nameof(GetBySlug), new { slug = created.Slug });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Redactor,Administrator")]
    [EndpointSummary("Update an existing article (Owner or Admin only)")]
    public async Task<Results<Ok<ArticleDetailDto>, NotFound, ForbidHttpResult>> Update(
        int id,
        [FromBody] UpdateArticleRequest request)
    {
        // 1. Fetch resource to check ownership
        var existing = await articleService.GetByIdAsync(id);
        if (existing is null)
            return TypedResults.NotFound();

        // 2. Resource-based authorization check
        var authResult = await authorizationService.AuthorizeAsync(User, existing, "CanEditArticle");
        if (!authResult.Succeeded)
            return TypedResults.Forbid();

        // 3. Execute update via ApplicationService
        var updated = await articleService.UpdateArticleAsync(request.ToDto(id));
        return TypedResults.Ok(updated!);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Redactor,Administrator")]
    [EndpointSummary("Delete an article (Owner or Admin only)")]
    public async Task<Results<NoContent, NotFound, ForbidHttpResult>> Delete(int id)
    {
        var existing = await articleService.GetByIdAsync(id);
        if (existing is null)
            return TypedResults.NotFound();

        var authResult = await authorizationService.AuthorizeAsync(User, existing, "CanEditArticle");
        if (!authResult.Succeeded)
            return TypedResults.Forbid();

        await articleService.DeleteArticleAsync(id);
        return TypedResults.NoContent();
    }
}