using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.IntegrationTests.Auth
{
    [Collection(PostgresCollection.Name)]
    public sealed class AuthorizationTests(PostgresFixture postgres) : IAsyncLifetime
    {
        private ApiFactory _factory = null!;

        public Task InitializeAsync()
        {
            _factory = new ApiFactory(postgres.CreateDatabaseConnectionString());
            return Task.CompletedTask;
        }

        public async Task DisposeAsync() => await _factory.DisposeAsync();

        [Theory]
        [InlineData("/test/authenticated")]
        [InlineData("/test/admin")]
        [InlineData("/test/employee")]
        public async Task Request_WithoutToken_Returns401ProblemDetails(string url)
        {
            var response = await _factory.CreateClient().GetAsync(url);

            await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Request_WithInvalidToken_Returns401()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");

            var response = await client.GetAsync("/test/authenticated");

            await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Employee_OnAdminEndpoint_Returns403ProblemDetails()
        {
            var client = await _factory.CreateEmployeeClientAsync();

            var response = await client.GetAsync("/test/admin");

            await AssertProblemAsync(response, HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Admin_OnEmployeeEndpoint_Returns403()
        {
            var client = await _factory.CreateAdminClientAsync();

            var response = await client.GetAsync("/test/employee");

            await AssertProblemAsync(response, HttpStatusCode.Forbidden);
        }

        [Theory]
        [InlineData("/test/authenticated")]
        [InlineData("/test/admin")]
        public async Task Admin_WithToken_IsAllowed(string url)
        {
            var client = await _factory.CreateAdminClientAsync();

            var response = await client.GetAsync(url);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        [Theory]
        [InlineData("/test/authenticated")]
        [InlineData("/test/employee")]
        public async Task Employee_WithToken_IsAllowed(string url)
        {
            var client = await _factory.CreateEmployeeClientAsync();

            var response = await client.GetAsync(url);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        [Fact]
        public async Task Health_WithoutToken_IsAllowed()
        {
            var response = await _factory.CreateClient().GetAsync("/health");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
        {
            Assert.Equal(expected, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;
            Assert.Equal((int)expected, problem.Status);
            Assert.False(string.IsNullOrWhiteSpace(problem.Title));
            Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
        }
    }
}
