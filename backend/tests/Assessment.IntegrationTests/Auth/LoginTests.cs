using System.Net;
using System.Net.Http.Json;
using Assessment.Infrastructure.Persistence;
using Assessment.Application.Auth;
using Assessment.Application.Auth.Contracts;
using Assessment.Api.Auth;
using Assessment.Api.Controllers;
using Assessment.Infrastructure.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Assessment.IntegrationTests.Auth
{
    [Collection(PostgresCollection.Name)]
    public sealed class LoginTests(PostgresFixture postgres) : IAsyncLifetime
    {
        private ApiFactory _factory = null!;
        private HttpClient _client = null!;

        public Task InitializeAsync()
        {
            _factory = new ApiFactory(postgres.CreateDatabaseConnectionString());
            _client = _factory.CreateClient();
            return Task.CompletedTask;
        }

        public async Task DisposeAsync() => await _factory.DisposeAsync();

        [Theory]
        [InlineData("svitlana@demo.local", ApiFactory.AdminPassword, "Admin", "Світлана")]
        [InlineData("andrii@demo.local", ApiFactory.EmployeePassword, "Employee", "Андрій")]
        public async Task Login_ValidCredentials_ReturnsTokenWithSubjectAndRole(string email, string password, string role, string fullName)
        {
            var response = await LoginAsync(email, password);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
            Assert.Equal(role, body.Role);
            Assert.Equal(fullName, body.FullName);
            Assert.InRange(body.ExpiresAt, DateTime.UtcNow.AddHours(8).AddMinutes(-1), DateTime.UtcNow.AddHours(8).AddMinutes(1));

            var token = new JsonWebToken(body.Token);
            Assert.Equal((await GetEmployeeIdAsync(email)).ToString(), token.Subject);
            Assert.Equal(role, token.GetClaim("role").Value);
        }

        [Theory]
        [InlineData("ANDRII@DEMO.LOCAL")]
        [InlineData("Andrii@Demo.Local")]
        [InlineData("  andrii@demo.local  ")]
        public async Task Login_EmailInAnyCase_Succeeds(string email)
        {
            var response = await LoginAsync(email, ApiFactory.EmployeePassword);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Login_WrongPasswordOrUnknownEmail_Returns401WithSameMessage()
        {
            var wrongPassword = await LoginAsync("andrii@demo.local", "wrong-password");
            var unknownEmail = await LoginAsync("nobody@demo.local", ApiFactory.EmployeePassword);

            Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);

            var wrongPasswordProblem = (await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>())!;
            var unknownEmailProblem = (await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>())!;
            Assert.Equal(AuthController.InvalidCredentialsMessage, wrongPasswordProblem.Detail);
            Assert.Equal(wrongPasswordProblem.Title, unknownEmailProblem.Title);
            Assert.Equal(wrongPasswordProblem.Detail, unknownEmailProblem.Detail);
        }

        [Fact]
        public async Task Login_TooManyAttempts_Returns429WithRetryAfter()
        {
            for (var i = 0; i < ApiFactory.LoginPermitLimit; i++)
            {
                Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync("andrii@demo.local", "wrong-password")).StatusCode);
            }

            var response = await LoginAsync("andrii@demo.local", ApiFactory.EmployeePassword);

            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
            Assert.NotNull(response.Headers.RetryAfter);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;
            Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
        }

        private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
            _client.PostAsJsonAsync("/api/auth/login", new { email, password });

        private async Task<int> GetEmployeeIdAsync(string email)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            return await db.Employees.Where(e => e.Email == email).Select(e => e.Id).SingleAsync();
        }
    }
}
