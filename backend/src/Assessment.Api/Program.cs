using Assessment.Api.Common.Errors;
using Assessment.Api.Common.OpenApi;
using Assessment.Api.Data;
using Assessment.Api.Features.Auth;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApiDocumentation();
builder.Services.AddErrorHandling();
builder.Services.AddPersistence();
builder.Services.AddJwtAuthentication();
builder.Services.AddRoleAuthorization();
builder.Services.AddLoginRateLimiting();

var app = builder.Build();

app.UseErrorHandling();
app.UseApiDocumentation();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

await app.InitializeDatabaseAsync();
await app.RunAsync();
