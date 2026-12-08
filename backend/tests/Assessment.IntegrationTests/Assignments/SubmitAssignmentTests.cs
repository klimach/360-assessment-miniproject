using Assessment.Infrastructure.Persistence;
using Assessment.Infrastructure.Persistence.Seed;
using Assessment.Application.Cycles;
using Assessment.Application.Cycles.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Assessment.IntegrationTests.Assignments
{
    [Collection(PostgresCollection.Name)]
    public sealed class SubmitAssignmentTests(PostgresFixture postgres) : IAsyncLifetime
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private const int Andrii = 3;
        private const int Maria = 4;
        private const int Ivan = 5;

        private static readonly object ValidBody = new
        {
            answers = new object[]
            {
                new { questionId = 1, rating = 4 },
                new { questionId = 2, rating = 4 },
                new { questionId = 3, text = "Частіше ділитися прогресом" }
            }
        };

        private ApiFactory _factory = null!;
        private HttpClient _admin = null!;

        public async Task InitializeAsync()
        {
            _factory = new ApiFactory(postgres.CreateDatabaseConnectionString());
            _admin = await _factory.CreateAdminClientAsync();
        }

        public async Task DisposeAsync() => await _factory.DisposeAsync();

        [Fact]
        public async Task WithoutToken_Returns401()
        {
            var response = await _factory.CreateClient().PostAsJsonAsync("/api/assignments/1/submit", ValidBody);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UnknownAssignment_Returns404ProblemDetails()
        {
            await StartCycleAsync();
            var client = await ClientForAsync(Andrii);

            var response = await client.PostAsJsonAsync("/api/assignments/999999/submit", ValidBody);

            await AssertProblemAsync(response, HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task SomeoneElsesAssignment_Returns403ProblemDetails_AndSavesNothing()
        {
            await StartCycleAsync();
            var mariasAssignment = await AssignmentIdAsync(reviewerId: Maria, revieweeId: Ivan);
            var client = await ClientForAsync(Andrii);

            var response = await client.PostAsJsonAsync($"/api/assignments/{mariasAssignment}/submit", ValidBody);

            await AssertProblemAsync(response, HttpStatusCode.Forbidden);
            Assert.Equal((0, 0), await CountsAsync());
        }

        [Fact]
        public async Task Admin_Returns403ProblemDetails()
        {
            await StartCycleAsync();
            var assignment = await AssignmentIdAsync(reviewerId: Andrii, revieweeId: Maria);

            var response = await _admin.PostAsJsonAsync($"/api/assignments/{assignment}/submit", ValidBody);

            await AssertProblemAsync(response, HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task ValidAnswers_Returns204_AndSavesAnswers()
        {
            await StartCycleAsync();
            var assignment = await AssignmentIdAsync(reviewerId: Andrii, revieweeId: Maria);
            var client = await ClientForAsync(Andrii);

            var response = await client.PostAsJsonAsync($"/api/assignments/{assignment}/submit", ValidBody);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal((3, 1), await CountsAsync());
        }

        [Fact]
        public async Task SecondSubmit_Returns409ProblemDetails_AndDoesNotDuplicateAnswers()
        {
            await StartCycleAsync();
            var assignment = await AssignmentIdAsync(reviewerId: Andrii, revieweeId: Maria);
            var client = await ClientForAsync(Andrii);
            (await client.PostAsJsonAsync($"/api/assignments/{assignment}/submit", ValidBody)).EnsureSuccessStatusCode();

            var response = await client.PostAsJsonAsync($"/api/assignments/{assignment}/submit", ValidBody);

            await AssertProblemAsync(response, HttpStatusCode.Conflict);
            Assert.Equal((3, 1), await CountsAsync());
        }

        [Fact]
        public async Task ClosedCycle_Returns409ProblemDetails()
        {
            var cycleId = await StartCycleAsync();
            var assignment = await AssignmentIdAsync(reviewerId: Andrii, revieweeId: Maria);
            (await _admin.PostAsync($"/api/cycles/{cycleId}/close", null)).EnsureSuccessStatusCode();
            var client = await ClientForAsync(Andrii);

            var response = await client.PostAsJsonAsync($"/api/assignments/{assignment}/submit", ValidBody);

            await AssertProblemAsync(response, HttpStatusCode.Conflict);
            Assert.Equal((0, 0), await CountsAsync());
        }

        [Fact]
        public async Task IncompleteAnswers_Returns400WithErrors_AndSavesNothing()
        {
            await StartCycleAsync();
            var assignment = await AssignmentIdAsync(reviewerId: Andrii, revieweeId: Maria);
            var client = await ClientForAsync(Andrii);
            var body = new { answers = new object[] { new { questionId = 1, rating = 4 } } };

            var response = await client.PostAsJsonAsync($"/api/assignments/{assignment}/submit", body);

            await AssertProblemAsync(response, HttpStatusCode.BadRequest);
            Assert.Contains("\"errors\"", await response.Content.ReadAsStringAsync());
            Assert.Equal((0, 0), await CountsAsync());
        }

        [Fact]
        public async Task RatingOutOfRange_Returns400_AndSavesNothing()
        {
            await StartCycleAsync();
            var assignment = await AssignmentIdAsync(reviewerId: Andrii, revieweeId: Maria);
            var client = await ClientForAsync(Andrii);
            var body = new
            {
                answers = new object[]
                {
                    new { questionId = 1, rating = 6 },
                    new { questionId = 2, rating = 4 },
                    new { questionId = 3, text = "ok" }
                }
            };

            var response = await client.PostAsJsonAsync($"/api/assignments/{assignment}/submit", body);

            await AssertProblemAsync(response, HttpStatusCode.BadRequest);
            Assert.Equal((0, 0), await CountsAsync());
        }

        [Fact]
        public async Task TwoConcurrentRequests_OneGets204AndOneGets409()
        {
            await StartCycleAsync();
            var assignment = await AssignmentIdAsync(reviewerId: Andrii, revieweeId: Maria);
            var client = await ClientForAsync(Andrii);
            var url = $"/api/assignments/{assignment}/submit";

            var responses = await Task.WhenAll(
                client.PostAsJsonAsync(url, ValidBody),
                client.PostAsJsonAsync(url, ValidBody));

            Assert.Equal(
                [HttpStatusCode.NoContent, HttpStatusCode.Conflict],
                responses.Select(r => r.StatusCode).OrderBy(c => c));
            Assert.Equal((3, 1), await CountsAsync());
        }

        private async Task<int> StartCycleAsync()
        {
            int templateId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                templateId = await db.Templates.Where(t => t.Name == DemoDataSeeder.BasicTemplate).Select(t => t.Id).SingleAsync();
            }

            var created = await _admin.PostAsJsonAsync("/api/cycles", new { name = "Осінь 2026", templateId });
            created.EnsureSuccessStatusCode();
            var id = (await created.Content.ReadFromJsonAsync<CycleDetails>(JsonOptions))!.Id;

            (await _admin.PostAsync($"/api/cycles/{id}/start", null)).EnsureSuccessStatusCode();
            return id;
        }

        private async Task<int> AssignmentIdAsync(int reviewerId, int revieweeId)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var assignment = await db.Assignments
                .AsNoTracking()
                .SingleAsync(a => a.ReviewerId == reviewerId && a.RevieweeId == revieweeId);
            return assignment.Id;
        }

        private async Task<HttpClient> ClientForAsync(int employeeId)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var employee = await db.Employees.AsNoTracking().SingleAsync(e => e.Id == employeeId);
            return await _factory.CreateAuthenticatedClientAsync(employee.Email, ApiFactory.EmployeePassword);
        }

        private async Task<(int Answers, int Submitted)> CountsAsync()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            return (await db.Answers.CountAsync(),
                    await db.Assignments.CountAsync(a => a.SubmittedAt != null));
        }

        private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
        {
            Assert.Equal(expected, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;
            Assert.Equal((int)expected, problem.Status);
        }
    }
}
