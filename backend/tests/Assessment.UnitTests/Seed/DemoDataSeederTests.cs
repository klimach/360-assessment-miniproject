using Assessment.Api.Data;
using Assessment.Api.Data.Seed;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Assessment.UnitTests.Seed
{
    public sealed class DemoDataSeederTests : IDisposable
    {
        private const string AdminPassword = "admin-pass";
        private const string EmployeePassword = "employee-pass";

        private readonly SqliteConnection _connection = new("DataSource=:memory:");
        private readonly DbContextOptions<AppDbContext> _dbOptions;
        private readonly PasswordHasher<Employee> _hasher = new();

        public DemoDataSeederTests()
        {
            _connection.Open();
            _dbOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
            using var db = new AppDbContext(_dbOptions);
            db.Database.EnsureCreated();
        }

        public void Dispose() => _connection.Dispose();

        [Fact]
        public async Task SeedAsync_CreatesEmployeesWithHierarchy()
        {
            await SeedAsync();

            await using var db = new AppDbContext(_dbOptions);
            var employees = await db.Employees.ToDictionaryAsync(e => e.FullName);

            Assert.Equal(new[] { "Світлана", "Олена", "Андрій", "Марія", "Іван" }.Order(), employees.Keys.Order());
            Assert.True(employees["Світлана"].IsAdmin);
            Assert.Null(employees["Світлана"].ManagerId);
            Assert.Null(employees["Олена"].ManagerId);
            Assert.All(["Андрій", "Марія", "Іван"], name => Assert.Equal(employees["Олена"].Id, employees[name].ManagerId));
            Assert.Single(employees.Values, e => e.IsAdmin);
        }

        [Fact]
        public async Task SeedAsync_CreatesCompetenciesAndTemplateWithQuestions()
        {
            await SeedAsync();

            await using var db = new AppDbContext(_dbOptions);
            var competencies = await db.Competencies.ToDictionaryAsync(c => c.Name, c => c.Id);
            var template = await db.Templates.SingleAsync();
            var questions = await db.Questions.OrderBy(q => q.Order).ToListAsync();

            Assert.Equal(2, competencies.Count);
            Assert.Equal(DemoDataSeeder.BasicTemplate, template.Name);
            Assert.Collection(questions,
                q => AssertQuestion(q, 1, QuestionType.Rating, competencies[DemoDataSeeder.CommunicationCompetency]),
                q => AssertQuestion(q, 2, QuestionType.Rating, competencies[DemoDataSeeder.ResponsibilityCompetency]),
                q => AssertQuestion(q, 3, QuestionType.Text, null));
            Assert.All(questions, q => Assert.Equal(template.Id, q.TemplateId));
            Assert.Empty(await db.Cycles.ToListAsync());
        }

        [Fact]
        public async Task SeedAsync_StoresOnlyPasswordHashes()
        {
            await SeedAsync();

            await using var db = new AppDbContext(_dbOptions);
            var svitlana = await db.Employees.SingleAsync(e => e.Email == "svitlana@demo.local");
            var andrii = await db.Employees.SingleAsync(e => e.Email == "andrii@demo.local");

            Assert.NotEqual(AdminPassword, svitlana.PasswordHash);
            Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(svitlana, svitlana.PasswordHash, AdminPassword));
            Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(andrii, andrii.PasswordHash, EmployeePassword));
            Assert.Equal(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(andrii, andrii.PasswordHash, AdminPassword));
        }

        [Fact]
        public async Task SeedAsync_RunTwice_DoesNotDuplicate()
        {
            await SeedAsync();
            await SeedAsync();

            await using var db = new AppDbContext(_dbOptions);
            Assert.Equal(5, await db.Employees.CountAsync());
            Assert.Equal(2, await db.Competencies.CountAsync());
            Assert.Equal(1, await db.Templates.CountAsync());
            Assert.Equal(3, await db.Questions.CountAsync());
        }

        [Fact]
        public async Task SeedAsync_WithoutPasswords_Throws()
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => SeedAsync(new SeedOptions()));

            Assert.Contains("Seed:AdminPassword", ex.Message);
        }

        [Fact]
        public async Task SeedAsync_WhenEmployeesExist_DoesNotRequirePasswords()
        {
            await SeedAsync();

            await SeedAsync(new SeedOptions());
        }

        private async Task SeedAsync(SeedOptions? options = null)
        {
            options ??= new SeedOptions { AdminPassword = AdminPassword, EmployeePassword = EmployeePassword };
            await using var db = new AppDbContext(_dbOptions);
            await new DemoDataSeeder(db, _hasher, Options.Create(options)).SeedAsync();
        }

        private static void AssertQuestion(Question q, int order, QuestionType type, int? competencyId)
        {
            Assert.Equal(order, q.Order);
            Assert.Equal(type, q.Type);
            Assert.Equal(competencyId, q.CompetencyId);
            Assert.False(string.IsNullOrWhiteSpace(q.Text));
        }
    }
}
