using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Assessment.Infrastructure.Persistence;
using Assessment.Infrastructure.Persistence.Seed;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Assessment.IntegrationTests.Reports
{
    [Collection(PostgresCollection.Name)]
    public sealed class ReportEndpointsTests(PostgresFixture postgres) : IAsyncLifetime
    {
        private const string Olena = "olena@demo.local";
        private const string Andrii = "andrii@demo.local";
        private const string Maria = "maria@demo.local";
        private const string Ivan = "ivan@demo.local";

        private ApiFactory _factory = null!;
        private HttpClient _admin = null!;

        public async Task InitializeAsync()
        {
            _factory = new ApiFactory(postgres.CreateDatabaseConnectionString());
            _admin = await _factory.CreateAdminClientAsync();
        }

        public async Task DisposeAsync() => await _factory.DisposeAsync();

        [Fact]
        public async Task Admin_GetsReport_MatchingControlExample()
        {
            var cycleId = await StartCycleAsync();
            await SubmitAsync(Andrii, Andrii, 4, 5, "Самооцінка");
            await SubmitAsync(Olena, Andrii, 3, 4, "Від керівника");
            await SubmitAsync(Maria, Andrii, 4, 4, "Від Марії");
            await SubmitAsync(Ivan, Andrii, 5, 4, "Від Івана");
            await CloseAsync(cycleId);

            var response = await _admin.GetAsync($"/api/cycles/{cycleId}/reports/{await EmployeeIdAsync(Andrii)}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

            Assert.Equal("Андрій", json.GetProperty("revieweeName").GetString());
            var competencies = json.GetProperty("competencies").EnumerateArray().ToList();
            Assert.Equal(["Відповідальність", "Комунікація"], competencies.Select(c => c.GetProperty("name").GetString()));

            var communication = competencies[1];
            Assert.Equal(4.0m, communication.GetProperty("self").GetProperty("average").GetDecimal());
            Assert.Equal(3.0m, communication.GetProperty("manager").GetProperty("average").GetDecimal());
            Assert.Equal(4.5m, communication.GetProperty("peer").GetProperty("average").GetDecimal());
            Assert.Equal("NotApplicable", communication.GetProperty("subordinate").GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Null, communication.GetProperty("subordinate").GetProperty("average").ValueKind);
            Assert.Equal(4.0m, communication.GetProperty("overall").GetDecimal());

            var textAnswers = json.GetProperty("textAnswers").EnumerateArray().Single();
            Assert.Equal(3, textAnswers.GetProperty("answers").GetArrayLength());
            Assert.Equal("Самооцінка", json.GetProperty("selfTextAnswers")[0].GetProperty("answer").GetString());
        }

        [Fact]
        public async Task Report_DoesNotContainReviewerData()
        {
            var cycleId = await StartCycleAsync();
            await SubmitAsync(Maria, Andrii, 4, 4, "ok");
            await SubmitAsync(Ivan, Andrii, 5, 4, "ok");
            await CloseAsync(cycleId);

            var body = await _admin.GetStringAsync($"/api/cycles/{cycleId}/reports/{await EmployeeIdAsync(Andrii)}");

            Assert.DoesNotContain("reviewer", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Марія", body);
            Assert.DoesNotContain("Іван", body);
        }

        [Fact]
        public async Task Employee_GetsOwnReport_AndSeesItInList()
        {
            var cycleId = await StartCycleAsync();
            await CloseAsync(cycleId);
            var client = await _factory.CreateAuthenticatedClientAsync(Andrii, ApiFactory.EmployeePassword);

            var list = await client.GetStringAsync("/api/my/reports");
            var response = await client.GetAsync($"/api/my/reports/{cycleId}");

            Assert.Contains($"\"cycleId\":{cycleId}", list);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task Employee_OnAdminReportEndpoint_Returns403()
        {
            var cycleId = await StartCycleAsync();
            await CloseAsync(cycleId);
            var client = await _factory.CreateAuthenticatedClientAsync(Andrii, ApiFactory.EmployeePassword);

            var response = await client.GetAsync($"/api/cycles/{cycleId}/reports/{await EmployeeIdAsync(Maria)}");

            await AssertProblemAsync(response, HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task ActiveCycle_Returns409()
        {
            var cycleId = await StartCycleAsync();
            var client = await _factory.CreateAuthenticatedClientAsync(Andrii, ApiFactory.EmployeePassword);

            var response = await client.GetAsync($"/api/my/reports/{cycleId}");

            await AssertProblemAsync(response, HttpStatusCode.Conflict);
            Assert.Equal("[]", await client.GetStringAsync("/api/my/reports"));
        }

        [Fact]
        public async Task NonParticipant_Returns404()
        {
            var cycleId = await StartCycleAsync();
            await CloseAsync(cycleId);

            var response = await _admin.GetAsync($"/api/my/reports/{cycleId}");

            await AssertProblemAsync(response, HttpStatusCode.NotFound);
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
            var id = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetInt32();

            (await _admin.PostAsync($"/api/cycles/{id}/start", null)).EnsureSuccessStatusCode();
            return id;
        }

        private async Task CloseAsync(int cycleId) =>
            (await _admin.PostAsync($"/api/cycles/{cycleId}/close", null)).EnsureSuccessStatusCode();

        private async Task SubmitAsync(string reviewerEmail, string revieweeEmail, int communication, int responsibility, string text)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var reviewerId = await EmployeeIdAsync(reviewerEmail);
            var revieweeId = await EmployeeIdAsync(revieweeEmail);
            var assignment = await db.Assignments.AsNoTracking()
                .SingleAsync(a => a.ReviewerId == reviewerId && a.RevieweeId == revieweeId);
            var questions = await db.Questions.AsNoTracking()
                .Where(q => db.Cycles.Any(c => c.Id == assignment.CycleId && c.TemplateId == q.TemplateId))
                .OrderBy(q => q.Order)
                .ToListAsync();

            var answers = questions.Select<Question, object>(q =>
                q.Type == QuestionType.Text
                    ? new { questionId = q.Id, text }
                    : new { questionId = q.Id, rating = q.Order == 1 ? communication : responsibility });

            var client = await _factory.CreateAuthenticatedClientAsync(reviewerEmail, ApiFactory.EmployeePassword);
            var response = await client.PostAsJsonAsync($"/api/assignments/{assignment.Id}/submit", new { answers });
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        private async Task<int> EmployeeIdAsync(string email)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            return await db.Employees.Where(e => e.Email == email).Select(e => e.Id).SingleAsync();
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
