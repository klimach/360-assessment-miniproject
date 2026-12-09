using Assessment.Api.Auth;
using Assessment.Api.Errors;
using Assessment.Api.OpenApi;
using Assessment.Application;
using Assessment.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters
        .Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddApiDocumentation();
builder.Services.AddErrorHandling();
builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddJwtAuthentication();
builder.Services.AddRoleAuthorization();
builder.Services.AddLoginRateLimiting();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseErrorHandling();
app.UseApiDocumentation();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

await app.Services.InitializeDatabaseAsync(app.Lifetime.ApplicationStopping);
await app.RunAsync();
