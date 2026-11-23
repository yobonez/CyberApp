using CyberApp.API.Middleware;
using CyberApp.API.PasswordValidators;
using CyberApp.API.ResourceAuthorization;
using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Models;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Infrastructure.Persistence;
using CyberApp.Shared.Errors;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace CyberApp.API;

public static class DependencyInjection
{
    private const string AuthFailureCodeKey = "auth.failure_code";

    public static IServiceCollection AddDB(this IServiceCollection services)
    {
        services.AddDbContext<ApplicationDbContext>((sp, opts) =>
        {
            var connectionOptionsService = sp.GetRequiredService<IOptions<ConnectionOptions>>();
            var options = connectionOptionsService.Value;

            string connectionString = options.DbCredentials;
            string dbVersion = options.DbVersion;

            opts.UseMySql(connectionString, ServerVersion.Parse(dbVersion));
        });

        return services;
    }

    public static IServiceCollection AddDBIdentity(this IServiceCollection services)
    {
        services.AddIdentityCore<ApplicationUser>(options => {
            options.SignIn.RequireConfirmedAccount = true;
            options.User.RequireUniqueEmail = true;

            // NIST SP 800-63B: length and a blocklist matter, composition rules do not.
            // (Minimum length 15 comes from PasswordValidation:MinimumLength, set below.)
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredUniqueChars = 1;
        })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddPasswordValidator<MaximumLengthPasswordValidator>()
                .AddPasswordValidator<AdvancedSequencePasswordValidator>()   // variant 3 rule, admin-toggleable
                .AddPasswordValidator<NistBadPasswordValidator>()            // common / context-specific passwords
                .AddPasswordValidator<PasswordHistoryValidator>()            // never reuse an old password
                .AddDefaultTokenProviders();

        services.AddOptions<IdentityOptions>()
            .Configure<IOptions<PasswordValidationOptions>>((identity, password) =>
                identity.Password.RequiredLength = password.Value.MinimumLength);

        return services;
    }

    public static IServiceCollection AddPasswordValidationOptions(this IServiceCollection services)
    {
        services.AddOptions<PasswordValidationOptions>()
            .BindConfiguration(PasswordValidationOptions.Password)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddApiErrorShape(this IServiceCollection services)
    {
        // Model-binding / [Required] failures use the same problem-details shape as every other error.
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var problem = new ValidationProblemDetails(context.ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Bad request",
                    Detail = "One or more fields are invalid.",
                    Instance = context.HttpContext.Request.Path
                };
                problem.Extensions["code"] = ErrorCodes.Validation;
                problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            };
        });

        return services;
    }

    public static IServiceCollection AddAuthenticationWithJwtBearer(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.Jwt)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
            {
                var secretKey = Encoding.UTF8.GetBytes(jwtOptions.Value.SecretKey!);

                options.MapInboundClaims = false;
                options.RequireHttpsMetadata = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ClockSkew = TimeSpan.Zero,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions!.Value.Issuer,
                    ValidAudience = jwtOptions!.Value.Audience,
                    RoleClaimType = "role",
                    IssuerSigningKey =
                        new SymmetricSecurityKey(secretKey)
                };
                options.Events = new JwtBearerEvents()
                {
                    // Every authenticated request: the JWT must belong to a live server-side session.
                    OnTokenValidated = async ctx =>
                    {
                        var services = ctx.HttpContext.RequestServices;
                        var sid = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;
                        var userName = ctx.Principal?.FindFirst("username")?.Value;

                        if (string.IsNullOrEmpty(sid))
                        {
                            ctx.HttpContext.Items[AuthFailureCodeKey] = ErrorCodes.Unauthenticated;
                            ctx.Fail("Token without a session id.");
                            return;
                        }

                        var validation = await services.GetRequiredService<ISessionService>().ValidateAndTouchAsync(sid);
                        if (validation.State != SessionState.Active)
                        {
                            ctx.HttpContext.Items[AuthFailureCodeKey] = ErrorCodes.SessionExpired;

                            if (validation.State is SessionState.Inactive or SessionState.AbsoluteExpired)
                            {
                                var reason = validation.State == SessionState.Inactive
                                    ? "Session voided after a period of inactivity."
                                    : "Session reached its maximum lifetime.";
                                await services.GetRequiredService<IAuditLogService>()
                                    .LogAsync(AuditActions.SessionExpired, AuditResult.Denied, reason, userName);
                            }

                            ctx.Fail("Session is no longer valid.");
                            return;
                        }

                        ctx.HttpContext.Items[PasswordChangeEnforcementMiddleware.ItemKey] = validation.MustChangePassword;

                        var client = services.GetRequiredService<IClientAuditContext>();
                        client.UserName = userName;
                        client.UserId = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                        client.SessionId = sid;
                    },

                    OnChallenge = async ctx =>
                    {
                        ctx.HandleResponse();

                        var code = ctx.HttpContext.Items[AuthFailureCodeKey] as string
                            ?? (ctx.AuthenticateFailure is SecurityTokenExpiredException ? ErrorCodes.TokenExpired : ErrorCodes.Unauthenticated);
                        await ProblemResponses.WriteAsync(ctx.HttpContext, StatusCodes.Status401Unauthorized, code,
                            "Authentication is required or the session has expired.");
                    },

                    OnForbidden = ctx => ProblemResponses.WriteAsync(ctx.HttpContext, StatusCodes.Status403Forbidden,
                        ErrorCodes.Forbidden, "You do not have permission to perform this action.")
                };
            });

        return services;
    }

    public static IServiceCollection AddAuthorizationWithResourceBasedAuth(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy("CanEditArticle", policy =>
                policy.Requirements.Add(new ArticleOwnerRequirement()));
        services.AddSingleton<IAuthorizationHandler, ArticleOwnerAuthorizationHandler>();

        return services;
    }
}
