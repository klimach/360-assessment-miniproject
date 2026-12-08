using System.Net.Http.Headers;
using System.Net.Http.Json;
using Assessment.Application.Auth;
using Assessment.Application.Auth.Contracts;
using Assessment.Api.Auth;
using Assessment.Infrastructure.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Assessment.IntegrationTests
{
    public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
    {
        public const string AdminPassword = "admin-password";
        public const string EmployeePassword = "employee-password";
        public const int LoginPermitLimit = 10;
        public const string JwtKey = "integration-tests-signing-key-0123456789";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:Default", connectionString);
            builder.UseSetting("Seed:AdminPassword", AdminPassword);
            builder.UseSetting("Seed:EmployeePassword", EmployeePassword);
            builder.UseSetting("Jwt:Key", JwtKey);
            builder.UseSetting("LoginRateLimit:PermitLimit", LoginPermitLimit.ToString());
            builder.ConfigureTestServices(services =>
                services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly));
        }

        public async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
        {
            var client = CreateClient();
            var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
            response.EnsureSuccessStatusCode();
            var login = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
            return client;
        }

        public Task<HttpClient> CreateAdminClientAsync() => CreateAuthenticatedClientAsync("svitlana@demo.local", AdminPassword);

        public Task<HttpClient> CreateEmployeeClientAsync() => CreateAuthenticatedClientAsync("andrii@demo.local", EmployeePassword);
    }
}
