using Assessment.Api.Common.Errors;
using Assessment.Api.Data;
using Assessment.Api.Features.Cycles;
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
            svc = new CycleService(db);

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

        private async Task<int> CreateCycleAsync(string name = "Осінь 2026") =>
            (await svc.CreateAsync(new CreateCycleRequest(name, 1))).Id;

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
            db.Assignments.Add(new Assignment
            {
                CycleId = id,
                ReviewerId = 2,
                RevieweeId = 2,
                Relation = Relation.Self,
                SubmittedAt = null
            });
            await db.SaveChangesAsync();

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
