using System.Net;
using System.Net.Http.Json;
using Assessment.IntegrationTests.TestEndpoints;
using Microsoft.AspNetCore.Mvc;

namespace Assessment.IntegrationTests.Errors
{
    [Collection(PostgresCollection.Name)]
    public sealed class ProblemDetailsTests(PostgresFixture postgres) : IAsyncLifetime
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
        [InlineData("forbidden", HttpStatusCode.Forbidden, "You cannot edit this assignment.")]
        [InlineData("not-found", HttpStatusCode.NotFound, "Cycle 42 was not found.")]
        [InlineData("conflict", HttpStatusCode.Conflict, "Cycle is already closed.")]
        public async Task BusinessException_IsMappedToStatusWithDetail(string kind, HttpStatusCode expected, string detail)
        {
            var response = await _client.GetAsync($"/test/throw/{kind}");

            var problem = await ReadProblemAsync<ProblemDetails>(response, expected);
            Assert.Equal(detail, problem.Detail);
        }

        [Fact]
        public async Task ValidationException_Returns400WithFieldErrors()
        {
            var response = await _client.GetAsync("/test/throw/validation");

            var problem = await ReadProblemAsync<ValidationProblemDetails>(response, HttpStatusCode.BadRequest);
            Assert.Equal("Full name is too long.", problem.Detail);
            Assert.Equal(["Full name is too long."], problem.Errors["FullName"]);
        }

        [Fact]
        public async Task InvalidModel_Returns400WithFieldErrorsAndDetail()
        {
            var response = await _client.PostAsJsonAsync("/test/validate", new { score = 10 });

            var problem = await ReadProblemAsync<ValidationProblemDetails>(response, HttpStatusCode.BadRequest);
            Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
            Assert.Contains("Name", problem.Errors.Keys);
            Assert.Contains("Score", problem.Errors.Keys);
        }

        [Fact]
        public async Task InvalidLoginRequest_Returns400WithFieldErrors()
        {
            var response = await _client.PostAsJsonAsync("/api/auth/login", new { email = "not-an-email", password = "" });

            var problem = await ReadProblemAsync<ValidationProblemDetails>(response, HttpStatusCode.BadRequest);
            Assert.Contains("Email", problem.Errors.Keys);
            Assert.Contains("Password", problem.Errors.Keys);
        }

        [Fact]
        public async Task UnhandledException_Returns500WithoutInternalDetails()
        {
            var response = await _client.GetAsync("/test/throw/unhandled");

            var body = await response.Content.ReadAsStringAsync();
            var problem = await ReadProblemAsync<ProblemDetails>(response, HttpStatusCode.InternalServerError);
            Assert.DoesNotContain(TestEndpointsController.UnhandledMessage, body);
            Assert.DoesNotContain(nameof(InvalidOperationException), body);
            Assert.DoesNotContain(nameof(TestEndpointsController), body);
            Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
        }

        [Fact]
        public async Task UnknownRoute_ForAuthenticatedUser_Returns404ProblemDetails()
        {
            var client = await _factory.CreateEmployeeClientAsync();

            var response = await client.GetAsync("/api/does-not-exist");

            await ReadProblemAsync<ProblemDetails>(response, HttpStatusCode.NotFound);
        }

        private static async Task<T> ReadProblemAsync<T>(HttpResponseMessage response, HttpStatusCode expected) where T : ProblemDetails
        {
            Assert.Equal(expected, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = (await response.Content.ReadFromJsonAsync<T>())!;
            Assert.Equal((int)expected, problem.Status);
            Assert.False(string.IsNullOrWhiteSpace(problem.Type));
            Assert.False(string.IsNullOrWhiteSpace(problem.Title));
            Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
            return problem;
        }
    }
}
