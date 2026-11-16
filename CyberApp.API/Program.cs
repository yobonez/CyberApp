using CyberApp.API;
using CyberApp.API.DocumentTransformers;
using CyberApp.API.Middleware;
using CyberApp.ApplicationService;
using CyberApp.ApplicationService.Interfaces;
using CyberApp.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();

builder.Services.AddDBConnectionOptions();
builder.Services.AddDB();
builder.Services.AddDBIdentity();
builder.Services.AddPasswordValidationOptions();
builder.Services.AddServices();
builder.Services.AddInfrastructure();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSeeder();
}

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddAuthenticationWithJwtBearer();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddOperationTransformer<AuthOperationTransformer>());



var app = builder.Build();

app.UseExceptionHandler();
app.UseMiddleware<LoginAuditMiddleware>();

app.UseHttpsRedirection();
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