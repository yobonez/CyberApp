using CyberApp.API;
using CyberApp.API.Middleware;
using CyberApp.ApplicationService;

using Scalar.AspNetCore;

var builder = WebApplication.CreateSlimBuilder(args);


builder.Services.AddControllers();

builder.Services.AddDBConnectionOptions();
builder.Services.AddDB();
builder.Services.AddDBIdentity();

builder.Services.AddAuthenticationWithJwtBearer();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseMiddleware<LoginAuditMiddleware>();

app.UseHttpsRedirection();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();

app.Run();