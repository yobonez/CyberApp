using CyberApp.Shared.DTO;
using Microsoft.AspNetCore.Authorization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace CyberApp.API.ResourceAuthorization;

public class ArticleOwnerRequirement : IAuthorizationRequirement { }
public class ArticleOwnerAuthorizationHandler
    : AuthorizationHandler<ArticleOwnerRequirement, ArticleDetailDto>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ArticleOwnerRequirement requirement,
        ArticleDetailDto resource)
    {
        if (context.User.IsInRole("Administrator"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var currentUserId = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!string.IsNullOrEmpty(currentUserId) && resource.AuthorId == currentUserId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
