using CyberApp.API.ResourceAuthorization;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace CyberApp.API;

public static class DependencyInjection
{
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
            options.Password.RequiredLength = 15;
        })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddPasswordValidator<AdvancedSequencePasswordValidator>()
                .AddDefaultTokenProviders();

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
                    OnTokenValidated = ctx =>
                    {
                        var revocationService = ctx.HttpContext.RequestServices
                            .GetRequiredService<ITokenRevocationService>();

                        var sid = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Sid)?.Value.ToString();

                        if (string.IsNullOrEmpty(sid) || revocationService.IsSessionRevoked(sid))
                        {
                            ctx.Fail("Session has been revoked.");
                        }

                        return Task.CompletedTask;
                    }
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
