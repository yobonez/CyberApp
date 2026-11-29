using CyberApp.API;
using CyberApp.API.DocumentTransformers;
using CyberApp.API.Middleware;
using CyberApp.ApplicationService;
using CyberApp.ApplicationService.Interfaces;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.Infrastructure;
using CyberApp.Domain.Entities.Identity;
using CyberApp.Infrastructure.Hashers;
using Microsoft.AspNetCore.Identity;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();
builder.Services.AddApiErrorShape();

builder.Services.AddDBConnectionOptions();
builder.Services.AddDB();
builder.Services.AddScoped<IPasswordHasher<ApplicationUser>, Argon2PasswordHasher<ApplicationUser>>();
builder.Services.AddDBIdentity();
builder.Services.AddPasswordValidationOptions();
builder.Services.AddSecurityOptions();
builder.Services.AddSmtpOptions();
builder.Services.AddServices();
builder.Services.AddTurnstileConfiguration();
builder.Services.AddHttpClient<ITurnstileService, CyberApp.ApplicationService.Services.TurnstileService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient<IDiscordWebhookService, CyberApp.ApplicationService.Services.DiscordWebhookService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddInfrastructure();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSeeder();
}

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddAuthenticationWithJwtBearer();
builder.Services.AddAuthorizationWithResourceBasedAuth();

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddOperationTransformer<AuthOperationTransformer>());



var app = builder.Build();

// Request context (IP) first, then the access-denial audit that wraps everything below it.
app.UseMiddleware<AuditContextMiddleware>();
app.UseMiddleware<AccessDeniedAuditMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseMiddleware<PasswordChangeEnforcementMiddleware>();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    var seeder = services.GetService<ISeeder>();
    await seeder!.Seed();
}

app.MapControllers();

app.Run();

/// <summary>Makes the entry point visible to integration tests (WebApplicationFactory&lt;Program&gt;).</summary>
public partial class Program;