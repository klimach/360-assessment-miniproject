using Assessment.Infrastructure.Repositories;
using Assessment.Application.Common.Exceptions;
using Assessment.Infrastructure.Persistence;
using Assessment.Application.Templates;
using Assessment.Application.Templates.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Assessment.UnitTests.Templates
{
    public class TemplateServiceTests
    {
        private readonly AppDbContext db;
        private readonly TemplateService svc;

        public TemplateServiceTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            db = new AppDbContext(options);
            svc = new TemplateService(
                new TemplateRepository(db), new CompetencyRepository(db), new CycleRepository(db), new UnitOfWork(db));

            db.Templates.Add(new Template { Id = 1, Name = "Базова анкета" });
            db.Competencies.Add(new Competency { Id = 1, Name = "Комунікація" });
            db.SaveChanges();
        }

        private static CreateQuestionRequest Rating(string text = "Питання?", int? competencyId = 1) =>
            new(QuestionType.Rating, text, competencyId);

        private static CreateQuestionRequest TextQuestion(string text = "Відгук?", int? competencyId = null) =>
            new(QuestionType.Text, text, competencyId);

        [Fact]
        public async Task Create_ReturnsTemplateWithoutQuestions_AndTrimsName()
        {
            var result = await svc.CreateAsync(new CreateTemplateRequest("  Нова анкета  "));

            Assert.True(result.Id > 0);
            Assert.Equal("Нова анкета", result.Name);
            Assert.Empty(result.Questions);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Create_Throws_WhenNameEmpty(string name)
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateTemplateRequest(name)));

            Assert.True(ex.Errors.ContainsKey("Name"));
        }

        [Fact]
        public async Task Create_Throws_WhenNameLongerThan200()
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateTemplateRequest(new string('a', 201))));
        }

        [Fact]
        public async Task GetAll_ReturnsQuestionCounts()
        {
            db.Templates.Add(new Template { Id = 2, Name = "Порожня" });
            await db.SaveChangesAsync();
            await svc.AddQuestionAsync(1, Rating());
            await svc.AddQuestionAsync(1, TextQuestion());

            var result = await svc.GetAllAsync();

            Assert.Equal(2, result.Single(t => t.Id == 1).QuestionCount);
            Assert.Equal(0, result.Single(t => t.Id == 2).QuestionCount);
        }

        [Fact]
        public async Task Get_Throws_WhenTemplateNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.GetAsync(9999));
        }

        [Fact]
        public async Task Get_ReturnsQuestionsInOrder()
        {
            db.Questions.AddRange(
                new Question { TemplateId = 1, Order = 3, Type = QuestionType.Text, Text = "Третє" },
                new Question { TemplateId = 1, Order = 1, Type = QuestionType.Rating, CompetencyId = 1, Text = "Перше" },
                new Question { TemplateId = 1, Order = 2, Type = QuestionType.Text, Text = "Друге" });
            await db.SaveChangesAsync();

            var result = await svc.GetAsync(1);

            Assert.Equal(new[] { 1, 2, 3 }, result.Questions.Select(q => q.Order).ToArray());
            Assert.Equal("Комунікація", result.Questions[0].CompetencyName);
            Assert.Null(result.Questions[1].CompetencyName);
        }

        [Fact]
        public async Task AddQuestion_Rating_WithCompetency_Succeeds()
        {
            var result = await svc.AddQuestionAsync(1, Rating());

            Assert.Equal(QuestionType.Rating, result.Type);
            Assert.Equal(1, result.CompetencyId);
            Assert.Equal("Комунікація", result.CompetencyName);
        }

        [Fact]
        public async Task AddQuestion_Text_WithoutCompetency_Succeeds()
        {
            var result = await svc.AddQuestionAsync(1, TextQuestion());

            Assert.Equal(QuestionType.Text, result.Type);
            Assert.Null(result.CompetencyId);
        }

        [Fact]
        public async Task AddQuestion_Throws_WhenRatingHasNoCompetency()
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.AddQuestionAsync(1, Rating(competencyId: null)));

            Assert.True(ex.Errors.ContainsKey("CompetencyId"));
        }

        [Fact]
        public async Task AddQuestion_Throws_WhenTextHasCompetency()
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.AddQuestionAsync(1, TextQuestion(competencyId: 1)));

            Assert.True(ex.Errors.ContainsKey("CompetencyId"));
        }

        [Fact]
        public async Task AddQuestion_Throws_WhenCompetencyDoesNotExist()
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => svc.AddQuestionAsync(1, Rating(competencyId: 9999)));
        }

        [Fact]
        public async Task AddQuestion_Throws_WhenTypeMissing()
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => svc.AddQuestionAsync(1, new CreateQuestionRequest(null, "Питання?", 1)));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task AddQuestion_Throws_WhenTextEmpty(string text)
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.AddQuestionAsync(1, TextQuestion(text)));

            Assert.True(ex.Errors.ContainsKey("Text"));
        }

        [Fact]
        public async Task AddQuestion_Throws_WhenTextLongerThan500()
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => svc.AddQuestionAsync(1, TextQuestion(new string('a', 501))));
        }

        [Fact]
        public async Task AddQuestion_Throws_WhenTemplateNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(
                () => svc.AddQuestionAsync(9999, Rating()));
        }

        [Fact]
        public async Task AddQuestion_AssignsOrderStartingFromOne_AndIncrements()
        {
            var first = await svc.AddQuestionAsync(1, Rating());
            var second = await svc.AddQuestionAsync(1, TextQuestion());

            Assert.Equal(1, first.Order);
            Assert.Equal(2, second.Order);
        }

        [Fact]
        public async Task AddQuestion_AfterDeletion_UsesMaxOrderPlusOne()
        {
            await svc.AddQuestionAsync(1, Rating("Перше"));
            var second = await svc.AddQuestionAsync(1, Rating("Друге"));
            await svc.AddQuestionAsync(1, TextQuestion("Третє"));

            await svc.DeleteQuestionAsync(1, second.Id);
            await svc.AddQuestionAsync(1, TextQuestion("Четверте"));

            var result = await svc.GetAsync(1);
            Assert.Equal(new[] { 1, 3, 4 }, result.Questions.Select(q => q.Order).ToArray());
        }

        [Fact]
        public async Task AddQuestion_OrderIsIndependentPerTemplate()
        {
            db.Templates.Add(new Template { Id = 2, Name = "Інша" });
            await db.SaveChangesAsync();
            await svc.AddQuestionAsync(1, Rating());
            await svc.AddQuestionAsync(1, Rating());

            var result = await svc.AddQuestionAsync(2, Rating());

            Assert.Equal(1, result.Order);
        }

        [Fact]
        public async Task AddQuestion_TrimsText()
        {
            var result = await svc.AddQuestionAsync(1, TextQuestion("  Відгук?  "));

            Assert.Equal("Відгук?", result.Text);
        }

        [Fact]
        public async Task DeleteQuestion_RemovesOnlyThatQuestion()
        {
            var first = await svc.AddQuestionAsync(1, Rating("Перше"));
            var second = await svc.AddQuestionAsync(1, Rating("Друге"));

            await svc.DeleteQuestionAsync(1, first.Id);

            var result = await svc.GetAsync(1);
            Assert.Single(result.Questions);
            Assert.Equal(second.Id, result.Questions[0].Id);
        }

        [Fact]
        public async Task DeleteQuestion_Throws_WhenQuestionNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.DeleteQuestionAsync(1, 9999));
        }

        [Fact]
        public async Task DeleteQuestion_Throws_WhenQuestionBelongsToAnotherTemplate()
        {
            db.Templates.Add(new Template { Id = 2, Name = "Інша" });
            await db.SaveChangesAsync();
            var other = await svc.AddQuestionAsync(2, Rating());

            await Assert.ThrowsAsync<NotFoundException>(() => svc.DeleteQuestionAsync(1, other.Id));
        }

        [Fact]
        public async Task DeleteQuestion_Throws_WhenTemplateNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.DeleteQuestionAsync(9999, 1));
        }

        [Theory]
        [InlineData(CycleStatus.Active)]
        [InlineData(CycleStatus.Closed)]
        public async Task AddQuestion_Throws_WhenTemplateUsedInActiveOrClosedCycle(CycleStatus status)
        {
            db.Cycles.Add(new Cycle { Name = "Осінь 2026", TemplateId = 1, Status = status });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.AddQuestionAsync(1, Rating()));
        }

        [Theory]
        [InlineData(CycleStatus.Active)]
        [InlineData(CycleStatus.Closed)]
        public async Task DeleteQuestion_Throws_WhenTemplateUsedInActiveOrClosedCycle(CycleStatus status)
        {
            var question = await svc.AddQuestionAsync(1, Rating());
            db.Cycles.Add(new Cycle { Name = "Осінь 2026", TemplateId = 1, Status = status });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.DeleteQuestionAsync(1, question.Id));

            Assert.Single((await svc.GetAsync(1)).Questions);
        }

        [Fact]
        public async Task AddAndDeleteQuestion_Allowed_WhenAllCyclesAreDraft()
        {
            db.Cycles.AddRange(
                new Cycle { Name = "Чернетка 1", TemplateId = 1, Status = CycleStatus.Draft },
                new Cycle { Name = "Чернетка 2", TemplateId = 1, Status = CycleStatus.Draft });
            await db.SaveChangesAsync();

            var added = await svc.AddQuestionAsync(1, Rating());
            await svc.DeleteQuestionAsync(1, added.Id);

            Assert.Empty((await svc.GetAsync(1)).Questions);
        }

        [Fact]
        public async Task AddQuestion_Allowed_WhenOtherTemplateIsUsed()
        {
            db.Templates.Add(new Template { Id = 2, Name = "Інша" });
            db.Cycles.Add(new Cycle { Name = "Осінь 2026", TemplateId = 2, Status = CycleStatus.Active });
            await db.SaveChangesAsync();

            var result = await svc.AddQuestionAsync(1, Rating());

            Assert.Equal(1, result.Order);
        }

        [Fact]
        public async Task AddQuestion_Throws_WhenUsedInOneActiveEvenIfAnotherIsDraft()
        {
            db.Cycles.AddRange(
                new Cycle { Name = "Чернетка", TemplateId = 1, Status = CycleStatus.Draft },
                new Cycle { Name = "Активний", TemplateId = 1, Status = CycleStatus.Active });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.AddQuestionAsync(1, Rating()));
        }

        [Fact]
        public async Task Get_StillWorks_WhenTemplateIsLocked()
        {
            db.Cycles.Add(new Cycle { Name = "Осінь 2026", TemplateId = 1, Status = CycleStatus.Active });
            await db.SaveChangesAsync();

            var result = await svc.GetAsync(1);

            Assert.Equal(1, result.Id);
        }
    }
}
