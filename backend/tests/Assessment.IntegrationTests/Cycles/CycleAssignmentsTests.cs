using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Assessment.Infrastructure.Persistence;
using Assessment.Infrastructure.Persistence.Seed;
using Assessment.Application.Cycles;
using Assessment.Application.Cycles.Contracts;
using Assessment.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Assessment.IntegrationTests.Cycles
{
    [Collection(PostgresCollection.Name)]
    public sealed class CycleAssignmentsTests(PostgresFixture postgres) : IAsyncLifetime
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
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
        public async Task StartedCycle_OnDemoData_Returns16AssignmentsAndZeroProgress()
        {
            var id = await CreateCycleAsync();
            (await _admin.PostAsync($"/api/cycles/{id}/start", null)).EnsureSuccessStatusCode();

            var result = await GetAssignmentsAsync(id);

            Assert.Equal(id, result.CycleId);
            Assert.Equal(CycleStatus.Active, result.Status);
            Assert.Equal(0, result.ProgressPercent);
            Assert.Equal(16, result.Assignments.Count);
            Assert.Equal(4, result.Assignments.Count(a => a.Relation == Relation.Self));
            Assert.Equal(3, result.Assignments.Count(a => a.Relation == Relation.Manager));
            Assert.Equal(3, result.Assignments.Count(a => a.Relation == Relation.Subordinate));
            Assert.Equal(6, result.Assignments.Count(a => a.Relation == Relation.Peer));
            Assert.DoesNotContain(result.Assignments, a => a.ReviewerName == "Світлана" || a.RevieweeName == "Світлана");
        }

        [Fact]
        public async Task StartedCycle_AfterOneSubmit_Returns6Percent()
        {
            var id = await CreateCycleAsync();
            (await _admin.PostAsync($"/api/cycles/{id}/start", null)).EnsureSuccessStatusCode();
            var submittedId = await SubmitAnyAssignmentAsync(id);

            var result = await GetAssignmentsAsync(id);

            Assert.Equal(6, result.ProgressPercent);
            Assert.True(result.Assignments.Single(a => a.Id == submittedId).IsSubmitted);
        }

        [Fact]
        public async Task DraftCycle_ReturnsEmptyListAndZeroProgress()
        {
            var id = await CreateCycleAsync();

            var result = await GetAssignmentsAsync(id);

            Assert.Equal(CycleStatus.Draft, result.Status);
            Assert.Equal(0, result.ProgressPercent);
            Assert.Empty(result.Assignments);
        }

        [Fact]
        public async Task Response_DoesNotContainAnswers()
        {
            var id = await CreateCycleAsync();
            (await _admin.PostAsync($"/api/cycles/{id}/start", null)).EnsureSuccessStatusCode();

            using var json = JsonDocument.Parse(await _admin.GetStringAsync($"/api/cycles/{id}/assignments"));

            Assert.Equal(
                ["cycleId", "status", "progressPercent", "assignments"],
                json.RootElement.EnumerateObject().Select(p => p.Name));
            Assert.Equal(
                ["id", "reviewerName", "revieweeName", "relation", "isSubmitted"],
                json.RootElement.GetProperty("assignments")[0].EnumerateObject().Select(p => p.Name));
        }

        [Fact]
        public async Task UnknownCycle_Returns404ProblemDetails()
        {
            var response = await _admin.GetAsync("/api/cycles/999999/assignments");

            await AssertProblemAsync(response, HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Employee_Returns403ProblemDetails()
        {
            var id = await CreateCycleAsync();
            var employee = await _factory.CreateEmployeeClientAsync();

            var response = await employee.GetAsync($"/api/cycles/{id}/assignments");

            await AssertProblemAsync(response, HttpStatusCode.Forbidden);
        }

        private async Task<int> CreateCycleAsync()
        {
            int templateId;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                templateId = await db.Templates.Where(t => t.Name == DemoDataSeeder.BasicTemplate).Select(t => t.Id).SingleAsync();
            }

            var response = await _admin.PostAsJsonAsync("/api/cycles", new { name = "Осінь 2026", templateId });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<CycleDetails>(JsonOptions))!.Id;
        }

        private async Task<int> SubmitAnyAssignmentAsync(int cycleId)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var assignment = await db.Assignments.OrderBy(a => a.Id).FirstAsync(a => a.CycleId == cycleId);
            assignment.SubmittedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return assignment.Id;
        }

        private async Task<CycleAssignmentsResponse> GetAssignmentsAsync(int cycleId)
        {
            var response = await _admin.GetAsync($"/api/cycles/{cycleId}/assignments");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<CycleAssignmentsResponse>(JsonOptions))!;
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
