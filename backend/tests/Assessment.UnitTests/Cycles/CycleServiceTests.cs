using Assessment.Infrastructure.Repositories;
using Assessment.Application.Common.Exceptions;
using Assessment.Infrastructure.Persistence;
using Assessment.Application.Cycles;
using Assessment.Application.Cycles.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Assessment.UnitTests.Cycles
{
    public class CycleServiceTests
    {
        private readonly AppDbContext db;
        private readonly CycleService svc;

        public CycleServiceTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            db = new AppDbContext(options);
            svc = CreateService(new AssignmentMatrixGenerator());

            db.Competencies.Add(new Competency { Id = 1, Name = "Комунікація" });
            db.Templates.Add(new Template { Id = 1, Name = "Базова анкета" });
            db.Questions.Add(new Question
            {
                Id = 1,
                TemplateId = 1,
                Order = 1,
                Type = QuestionType.Rating,
                CompetencyId = 1,
                Text = "Питання?"
            });
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Світлана", Email = "svitlana@test.com", PasswordHash = "hash", IsAdmin = true },
                new Employee { Id = 2, FullName = "Олена", Email = "olena@test.com", PasswordHash = "hash" });
            db.SaveChanges();
        }

        private CycleService CreateService(IAssignmentMatrixGenerator generator) =>
            new(new CycleRepository(db), new TemplateRepository(db), new EmployeeRepository(db),
                new AssignmentRepository(db), new UnitOfWork(db), generator);

        private async Task<int> CreateCycleAsync(string name = "Осінь 2026") =>
            (await svc.CreateAsync(new CreateCycleRequest(name, 1))).Id;

        private void AddDemoDevelopers()
        {
            db.Employees.AddRange(
                new Employee { Id = 3, FullName = "Андрій", Email = "andrii@test.com", PasswordHash = "hash", ManagerId = 2 },
                new Employee { Id = 4, FullName = "Марія", Email = "maria@test.com", PasswordHash = "hash", ManagerId = 2 },
                new Employee { Id = 5, FullName = "Іван", Email = "ivan@test.com", PasswordHash = "hash", ManagerId = 2 });
            db.SaveChanges();
        }

        private sealed class FailingGenerator : IAssignmentMatrixGenerator
        {
            public IReadOnlyList<Assignment> Generate(int cycleId, IEnumerable<Employee> employees) =>
                throw new InvalidOperationException("Generation failed.");
        }

        [Fact]
        public async Task Create_SetsStatusDraft_AndReturnsTemplateName()
        {
            var result = await svc.CreateAsync(new CreateCycleRequest("  Осінь 2026  ", 1));

            Assert.Equal(CycleStatus.Draft, result.Status);
            Assert.Equal("Осінь 2026", result.Name);
            Assert.Equal(1, result.TemplateId);
            Assert.Equal("Базова анкета", result.TemplateName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Create_Throws_WhenNameEmpty(string name)
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateCycleRequest(name, 1)));

            Assert.True(ex.Errors.ContainsKey("Name"));
        }

        [Fact]
        public async Task Create_Throws_WhenNameLongerThan200()
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateCycleRequest(new string('a', 201), 1)));
        }

        [Fact]
        public async Task Create_Throws_WhenTemplateIdMissing()
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateCycleRequest("Осінь 2026", null)));
        }

        [Fact]
        public async Task Create_Throws_WhenTemplateNotFound()
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateCycleRequest("Осінь 2026", 9999)));

            Assert.True(ex.Errors.ContainsKey("TemplateId"));
        }

        [Fact]
        public async Task Create_Throws_WhenTemplateHasNoQuestions()
        {
            db.Templates.Add(new Template { Id = 2, Name = "Порожня" });
            await db.SaveChangesAsync();

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateCycleRequest("Осінь 2026", 2)));

            Assert.True(ex.Errors.ContainsKey("TemplateId"));
        }

        [Fact]
        public async Task Create_Throws_WhenTemplateHasOnlyTextQuestions()
        {
            db.Templates.Add(new Template { Id = 2, Name = "Лише текст" });
            db.Questions.Add(new Question
            {
                Id = 2,
                TemplateId = 2,
                Order = 1,
                Type = QuestionType.Text,
                Text = "Відгук?"
            });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateCycleRequest("Осінь 2026", 2)));
        }

        [Fact]
        public async Task Get_Throws_WhenCycleNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.GetAsync(9999));
        }

        [Fact]
        public async Task GetAll_ReturnsCyclesWithTemplateName_NewestFirst()
        {
            var first = await CreateCycleAsync("Весна 2026");
            var second = await CreateCycleAsync("Осінь 2026");

            var result = await svc.GetAllAsync();

            Assert.Equal(new[] { second, first }, result.Select(c => c.Id).ToArray());
            Assert.All(result, c => Assert.Equal("Базова анкета", c.TemplateName));
        }

        [Fact]
        public async Task Start_ChangesStatusFromDraftToActive()
        {
            var id = await CreateCycleAsync();

            var result = await svc.StartAsync(id);

            Assert.Equal(CycleStatus.Active, result.Status);
        }

        [Fact]
        public async Task Start_Throws_WhenCycleNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.StartAsync(9999));
        }

        [Theory]
        [InlineData(CycleStatus.Active)]
        [InlineData(CycleStatus.Closed)]
        public async Task Start_Throws_WhenCycleIsNotDraft(CycleStatus status)
        {
            db.Cycles.Add(new Cycle { Id = 1, Name = "Осінь 2026", TemplateId = 1, Status = status });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.StartAsync(1));

            Assert.Equal(status, (await svc.GetAsync(1)).Status);
        }

        [Fact]
        public async Task Start_Throws_WhenSecondCycleStartedWhileAnotherIsActive()
        {
            var first = await CreateCycleAsync("Перший");
            var second = await CreateCycleAsync("Другий");
            await svc.StartAsync(first);

            await Assert.ThrowsAsync<ConflictException>(() => svc.StartAsync(second));

            Assert.Equal(CycleStatus.Draft, (await svc.GetAsync(second)).Status);
        }

        [Fact]
        public async Task Start_Allowed_WhenPreviousCycleIsClosed()
        {
            var first = await CreateCycleAsync("Перший");
            var second = await CreateCycleAsync("Другий");
            await svc.StartAsync(first);
            await svc.CloseAsync(first);

            var result = await svc.StartAsync(second);

            Assert.Equal(CycleStatus.Active, result.Status);
        }

        [Fact]
        public async Task Start_Throws_WhenRatingQuestionWasRemovedFromTemplateAfterCreation()
        {
            var id = await CreateCycleAsync();
            var question = await db.Questions.SingleAsync(q => q.Id == 1);
            db.Questions.Remove(question);
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.StartAsync(id));

            Assert.Equal(CycleStatus.Draft, (await svc.GetAsync(id)).Status);
        }

        [Fact]
        public async Task Start_Throws_WhenOnlyTextQuestionsRemainInTemplate()
        {
            var id = await CreateCycleAsync();
            db.Questions.Remove(await db.Questions.SingleAsync(q => q.Id == 1));
            db.Questions.Add(new Question { Id = 5, TemplateId = 1, Order = 2, Type = QuestionType.Text, Text = "Відгук?" });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.StartAsync(id));
        }

        [Fact]
        public async Task Start_Throws_WhenThereAreNoNonAdminEmployees()
        {
            var id = await CreateCycleAsync();
            db.Employees.RemoveRange(db.Employees.Where(e => !e.IsAdmin));
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.StartAsync(id));
        }

        [Fact]
        public async Task Start_GeneratesAssignmentMatrixForDemoHierarchy()
        {
            AddDemoDevelopers();
            var id = await CreateCycleAsync();

            await svc.StartAsync(id);

            var assignments = await db.Assignments.AsNoTracking().ToListAsync();
            Assert.Equal(16, assignments.Count);
            Assert.All(assignments, a => Assert.Equal(id, a.CycleId));
            Assert.DoesNotContain(assignments, a => a.ReviewerId == 1 || a.RevieweeId == 1);
        }

        [Fact]
        public async Task Start_WhenGenerationFails_KeepsDraftAndCreatesNoAssignments()
        {
            var failingSvc = CreateService(new FailingGenerator());
            var id = await CreateCycleAsync();

            await Assert.ThrowsAsync<InvalidOperationException>(() => failingSvc.StartAsync(id));

            db.ChangeTracker.Clear();
            Assert.Equal(CycleStatus.Draft, (await svc.GetAsync(id)).Status);
            Assert.Empty(await db.Assignments.ToListAsync());
        }

        [Fact]
        public async Task Start_DoesNotGenerateAssignments_WhenStartIsRejected()
        {
            var first = await CreateCycleAsync("Перший");
            var second = await CreateCycleAsync("Другий");
            await svc.StartAsync(first);

            await Assert.ThrowsAsync<ConflictException>(() => svc.StartAsync(second));

            Assert.DoesNotContain(await db.Assignments.ToListAsync(), a => a.CycleId == second);
        }

        [Fact]
        public async Task Matrix_IsSnapshot_NotAffectedByLaterHierarchyChanges()
        {
            AddDemoDevelopers();
            var id = await CreateCycleAsync();
            await svc.StartAsync(id);

            var andrii = await db.Employees.SingleAsync(e => e.Id == 3);
            andrii.ManagerId = null;
            db.Employees.Add(new Employee { Id = 6, FullName = "Новий", Email = "new@test.com", PasswordHash = "hash", ManagerId = 2 });
            await db.SaveChangesAsync();

            Assert.Equal(16, await db.Assignments.CountAsync(a => a.CycleId == id));
            Assert.Contains(await db.Assignments.ToListAsync(),
                a => a.ReviewerId == 2 && a.RevieweeId == 3 && a.Relation == Relation.Manager);
        }

        [Fact]
        public async Task GetAssignments_Throws_WhenCycleNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.GetAssignmentsAsync(9999));
        }

        [Fact]
        public async Task GetAssignments_ForDraftCycle_ReturnsEmptyListAndZeroProgress()
        {
            var id = await CreateCycleAsync();

            var result = await svc.GetAssignmentsAsync(id);

            Assert.Equal(id, result.CycleId);
            Assert.Equal(CycleStatus.Draft, result.Status);
            Assert.Equal(0, result.ProgressPercent);
            Assert.Empty(result.Assignments);
        }

        [Fact]
        public async Task GetAssignments_AfterStart_ReturnsAllRowsWithNamesAndZeroProgress()
        {
            AddDemoDevelopers();
            var id = await CreateCycleAsync();
            await svc.StartAsync(id);

            var result = await svc.GetAssignmentsAsync(id);

            Assert.Equal(CycleStatus.Active, result.Status);
            Assert.Equal(0, result.ProgressPercent);
            Assert.Equal(16, result.Assignments.Count);
            Assert.All(result.Assignments, a => Assert.False(a.IsSubmitted));
            Assert.Contains(result.Assignments,
                a => a.ReviewerName == "Марія" && a.RevieweeName == "Андрій" && a.Relation == Relation.Peer);
            Assert.Contains(result.Assignments,
                a => a.ReviewerName == "Олена" && a.RevieweeName == "Андрій" && a.Relation == Relation.Manager);
            Assert.Contains(result.Assignments,
                a => a.ReviewerName == "Андрій" && a.RevieweeName == "Олена" && a.Relation == Relation.Subordinate);
        }

        [Fact]
        public async Task GetAssignments_AfterOneSubmit_Returns6Percent()
        {
            AddDemoDevelopers();
            var id = await CreateCycleAsync();
            await svc.StartAsync(id);
            var submitted = await db.Assignments.FirstAsync(a => a.Relation == Relation.Peer);
            submitted.SubmittedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();

            var result = await svc.GetAssignmentsAsync(id);

            Assert.Equal(6, result.ProgressPercent);
            Assert.True(result.Assignments.Single(a => a.Id == submitted.Id).IsSubmitted);
            Assert.Single(result.Assignments, a => a.IsSubmitted);
        }

        [Theory]
        [InlineData(2, 16, 13)]
        [InlineData(3, 16, 19)]
        [InlineData(1, 8, 13)]
        [InlineData(1, 3, 33)]
        [InlineData(2, 3, 67)]
        [InlineData(4, 4, 100)]
        public async Task GetAssignments_RoundsProgressToNearestInteger(int submitted, int total, int expected)
        {
            db.Cycles.Add(new Cycle { Id = 1, Name = "Осінь 2026", TemplateId = 1, Status = CycleStatus.Active });
            for (var i = 0; i < total; i++)
            {
                db.Assignments.Add(new Assignment
                {
                    CycleId = 1,
                    ReviewerId = 2,
                    RevieweeId = 2,
                    Relation = Relation.Self,
                    SubmittedAt = i < submitted ? DateTime.UtcNow : null
                });
            }
            await db.SaveChangesAsync();

            var result = await svc.GetAssignmentsAsync(1);

            Assert.Equal(expected, result.ProgressPercent);
        }

        [Fact]
        public async Task GetAssignments_ForClosedCycle_StillReturnsMatrixAndProgress()
        {
            var id = await CreateCycleAsync();
            await svc.StartAsync(id);
            var assignment = await db.Assignments.SingleAsync();
            assignment.SubmittedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            await svc.CloseAsync(id);

            var result = await svc.GetAssignmentsAsync(id);

            Assert.Equal(CycleStatus.Closed, result.Status);
            Assert.Equal(100, result.ProgressPercent);
            Assert.Single(result.Assignments);
        }

        [Fact]
        public async Task GetAssignments_ReturnsOnlyAssignmentsOfRequestedCycle()
        {
            var first = await CreateCycleAsync("Перший");
            await svc.StartAsync(first);
            await svc.CloseAsync(first);
            var second = await CreateCycleAsync("Другий");
            await svc.StartAsync(second);

            var result = await svc.GetAssignmentsAsync(second);

            var ids = await db.Assignments.Where(a => a.CycleId == second).Select(a => a.Id).ToListAsync();
            Assert.Equal(ids.Order(), result.Assignments.Select(a => a.Id).Order());
        }

        [Fact]
        public async Task Close_ChangesStatusFromActiveToClosed()
        {
            var id = await CreateCycleAsync();
            await svc.StartAsync(id);

            var result = await svc.CloseAsync(id);

            Assert.Equal(CycleStatus.Closed, result.Status);
        }

        [Fact]
        public async Task Close_Throws_WhenCycleNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.CloseAsync(9999));
        }

        [Theory]
        [InlineData(CycleStatus.Draft)]
        [InlineData(CycleStatus.Closed)]
        public async Task Close_Throws_WhenCycleIsNotActive(CycleStatus status)
        {
            db.Cycles.Add(new Cycle { Id = 1, Name = "Осінь 2026", TemplateId = 1, Status = status });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.CloseAsync(1));

            Assert.Equal(status, (await svc.GetAsync(1)).Status);
        }

        [Fact]
        public async Task Close_Twice_Throws_OnSecondCall()
        {
            var id = await CreateCycleAsync();
            await svc.StartAsync(id);
            await svc.CloseAsync(id);

            await Assert.ThrowsAsync<ConflictException>(() => svc.CloseAsync(id));
        }

        [Fact]
        public async Task Close_LeavesUnsubmittedAssignmentsUntouched()
        {
            var id = await CreateCycleAsync();
            await svc.StartAsync(id);

            await svc.CloseAsync(id);

            var assignment = await db.Assignments.AsNoTracking().SingleAsync();
            Assert.Null(assignment.SubmittedAt);
        }

        [Fact]
        public async Task FullLifecycle_Draft_Active_Closed_ThenNoMoreTransitions()
        {
            var id = await CreateCycleAsync();
            Assert.Equal(CycleStatus.Draft, (await svc.GetAsync(id)).Status);

            await svc.StartAsync(id);
            await Assert.ThrowsAsync<ConflictException>(() => svc.StartAsync(id));

            await svc.CloseAsync(id);
            await Assert.ThrowsAsync<ConflictException>(() => svc.CloseAsync(id));
            await Assert.ThrowsAsync<ConflictException>(() => svc.StartAsync(id));

            Assert.Equal(CycleStatus.Closed, (await svc.GetAsync(id)).Status);
        }
    }
}
