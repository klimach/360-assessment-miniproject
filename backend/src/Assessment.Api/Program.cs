using Assessment.Api.Common.Errors;
using Assessment.Api.Common.OpenApi;
using Assessment.Api.Data;
using Assessment.Api.Features.Assignments;
using Assessment.Api.Features.Auth;
using Assessment.Api.Features.Competencies;
using Assessment.Api.Features.Cycles;
using Assessment.Api.Features.Employees;
using Assessment.Api.Features.Reports;
using Assessment.Api.Features.Templates;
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
builder.Services.AddPersistence();
builder.Services.AddJwtAuthentication();
builder.Services.AddRoleAuthorization();
builder.Services.AddLoginRateLimiting();
builder.Services.AddEmployees();
builder.Services.AddCompetencies();
builder.Services.AddTemplates();
builder.Services.AddCycles();
builder.Services.AddAssignments();
builder.Services.AddReports();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseErrorHandling();
app.UseApiDocumentation();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

await app.InitializeDatabaseAsync();
await app.RunAsync();
