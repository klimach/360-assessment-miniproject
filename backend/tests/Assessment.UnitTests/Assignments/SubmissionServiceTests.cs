using Assessment.Infrastructure.Repositories;
using Assessment.Application.Common.Exceptions;
using Assessment.Infrastructure.Persistence;
using Assessment.Application.Assignments;
using Assessment.Application.Assignments.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Assessment.UnitTests.Assignments
{
    public class SubmissionServiceTests
    {
        private readonly AppDbContext db;
        private readonly SubmissionService svc;

        public SubmissionServiceTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            db = new AppDbContext(options);
            svc = new SubmissionService(
                new AssignmentRepository(db), new CycleRepository(db), new TemplateRepository(db),
                new UnitOfWork(db), TimeProvider.System);

            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Світлана", Email = "svitlana@test.com", PasswordHash = "hash", IsAdmin = true },
                new Employee { Id = 2, FullName = "Олена", Email = "olena@test.com", PasswordHash = "hash" },
                new Employee { Id = 3, FullName = "Андрій", Email = "andrii@test.com", PasswordHash = "hash", ManagerId = 2 },
                new Employee { Id = 4, FullName = "Марія", Email = "maria@test.com", PasswordHash = "hash", ManagerId = 2 });
            db.Competencies.AddRange(
                new Competency { Id = 1, Name = "Комунікація" },
                new Competency { Id = 2, Name = "Відповідальність" });
            db.Templates.AddRange(
                new Template { Id = 1, Name = "Базова анкета" },
                new Template { Id = 2, Name = "Інша анкета" });
            db.Questions.AddRange(
                new Question { Id = 1, TemplateId = 1, Order = 1, Type = QuestionType.Rating, CompetencyId = 1, Text = "Комунікація?" },
                new Question { Id = 2, TemplateId = 1, Order = 2, Type = QuestionType.Rating, CompetencyId = 2, Text = "Відповідальність?" },
                new Question { Id = 3, TemplateId = 1, Order = 3, Type = QuestionType.Text, Text = "Що покращити?" },
                new Question { Id = 10, TemplateId = 2, Order = 1, Type = QuestionType.Text, Text = "Чуже питання" });
            db.Cycles.Add(new Cycle { Id = 1, Name = "Осінь 2026", TemplateId = 1, Status = CycleStatus.Active });
            db.Assignments.AddRange(
                new Assignment { Id = 1, CycleId = 1, ReviewerId = 3, RevieweeId = 4, Relation = Relation.Peer },
                new Assignment { Id = 2, CycleId = 1, ReviewerId = 4, RevieweeId = 3, Relation = Relation.Peer });
            db.SaveChanges();
        }

        private static SubmitAnswersRequest Valid() => new(
        [
            new AnswerRequest(1, 4),
        new AnswerRequest(2, 4),
        new AnswerRequest(3, Text: "Частіше ділитися прогресом")
        ]);

        private async Task AssertNothingSavedAsync(int assignmentId = 1)
        {
            Assert.Empty(await db.Answers.AsNoTracking().ToListAsync());
            Assert.Null((await db.Assignments.AsNoTracking().SingleAsync(a => a.Id == assignmentId)).SubmittedAt);
        }

        [Fact]
        public async Task Submit_Valid_SavesAnswersAndSetsSubmittedAt()
        {
            var before = DateTime.UtcNow;

            await svc.SubmitAsync(3, 1, Valid());

            var assignment = await db.Assignments.AsNoTracking().SingleAsync(a => a.Id == 1);
            Assert.NotNull(assignment.SubmittedAt);
            Assert.Equal(DateTimeKind.Utc, assignment.SubmittedAt!.Value.Kind);
            Assert.InRange(assignment.SubmittedAt.Value, before.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));

            var answers = await db.Answers.AsNoTracking().Where(a => a.AssignmentId == 1).OrderBy(a => a.QuestionId).ToListAsync();
            Assert.Equal(3, answers.Count);
            Assert.Equal(4, answers[0].Rating);
            Assert.Null(answers[0].Text);
            Assert.Equal(4, answers[1].Rating);
            Assert.Null(answers[2].Rating);
            Assert.Equal("Частіше ділитися прогресом", answers[2].Text);
        }

        [Fact]
        public async Task Submit_Valid_TrimsText()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 3),
            new AnswerRequest(2, 5),
            new AnswerRequest(3, Text: "   Планувати час   ")
            ]);

            await svc.SubmitAsync(3, 1, request);

            var text = await db.Answers.AsNoTracking().Where(a => a.QuestionId == 3).Select(a => a.Text).SingleAsync();
            Assert.Equal("Планувати час", text);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(5)]
        public async Task Submit_Valid_AcceptsRatingBoundaries(double rating)
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, (decimal)rating),
            new AnswerRequest(2, (decimal)rating),
            new AnswerRequest(3, Text: "ok")
            ]);

            await svc.SubmitAsync(3, 1, request);

            Assert.Equal(3, await db.Answers.CountAsync());
        }

        [Fact]
        public async Task Submit_Valid_AcceptsTextOfExactly1000Characters()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 4),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: new string('a', 1000))
            ]);

            await svc.SubmitAsync(3, 1, request);

            Assert.Equal(3, await db.Answers.CountAsync());
        }

        [Fact]
        public async Task Submit_Valid_DoesNotTouchOtherAssignments()
        {
            await svc.SubmitAsync(3, 1, Valid());

            var other = await db.Assignments.AsNoTracking().SingleAsync(a => a.Id == 2);
            Assert.Null(other.SubmittedAt);
            Assert.DoesNotContain(await db.Answers.AsNoTracking().ToListAsync(), a => a.AssignmentId == 2);
        }

        [Fact]
        public async Task Submit_Throws_NotFound_WhenAssignmentDoesNotExist()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.SubmitAsync(3, 9999, Valid()));
        }

        [Fact]
        public async Task Submit_Throws_Forbidden_WhenUserIsNotTheReviewer()
        {
            await Assert.ThrowsAsync<ForbiddenException>(() => svc.SubmitAsync(3, 2, Valid()));

            await AssertNothingSavedAsync(2);
        }

        [Fact]
        public async Task Submit_Throws_Forbidden_ForAdmin()
        {
            await Assert.ThrowsAsync<ForbiddenException>(() => svc.SubmitAsync(1, 1, Valid()));
        }

        [Fact]
        public async Task Submit_Throws_Conflict_WhenCycleIsClosed()
        {
            (await db.Cycles.SingleAsync(c => c.Id == 1)).Status = CycleStatus.Closed;
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(() => svc.SubmitAsync(3, 1, Valid()));

            await AssertNothingSavedAsync();
        }

        [Fact]
        public async Task Submit_Throws_Conflict_OnSecondSubmit_AndDoesNotDuplicateAnswers()
        {
            await svc.SubmitAsync(3, 1, Valid());

            await Assert.ThrowsAsync<ConflictException>(() => svc.SubmitAsync(3, 1, Valid()));

            Assert.Equal(3, await db.Answers.CountAsync());
        }

        [Fact]
        public async Task Submit_Throws_Conflict_BeforeValidation_WhenAlreadySubmitted()
        {
            await svc.SubmitAsync(3, 1, Valid());

            await Assert.ThrowsAsync<ConflictException>(
                () => svc.SubmitAsync(3, 1, new SubmitAnswersRequest([])));
        }

        [Fact]
        public async Task Submit_Throws_Forbidden_BeforeConflict_WhenCycleIsClosed()
        {
            (await db.Cycles.SingleAsync(c => c.Id == 1)).Status = CycleStatus.Closed;
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ForbiddenException>(() => svc.SubmitAsync(3, 2, Valid()));
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenAnswerIsMissing()
        {
            var request = new SubmitAnswersRequest([new AnswerRequest(1, 4), new AnswerRequest(2, 4)]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers"));
            await AssertNothingSavedAsync();
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenAnswersListIsEmpty()
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.SubmitAsync(3, 1, new SubmitAnswersRequest([])));

            Assert.True(ex.Errors.ContainsKey("answers"));
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenAnswersIsNull()
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.SubmitAsync(3, 1, new SubmitAnswersRequest(null!)));

            Assert.True(ex.Errors.ContainsKey("answers"));
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenAnswerItemIsNull()
        {
            var request = new SubmitAnswersRequest([null!, new AnswerRequest(2, 4), new AnswerRequest(3, Text: "ok")]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[0]"));
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenQuestionIdIsDuplicated()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 4),
            new AnswerRequest(1, 5),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: "ok")
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[1].questionId"));
            await AssertNothingSavedAsync();
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenQuestionBelongsToAnotherTemplate()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 4),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: "ok"),
            new AnswerRequest(10, Text: "чуже")
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[3].questionId"));
            await AssertNothingSavedAsync();
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenQuestionDoesNotExist()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 4),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: "ok"),
            new AnswerRequest(9999, 4)
            ]);

            await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        [InlineData(3.5)]
        [InlineData(-1)]
        [InlineData(4.01)]
        public async Task Submit_Throws_Validation_WhenRatingIsInvalid(double rating)
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, (decimal)rating),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: "ok")
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[0].rating"));
            await AssertNothingSavedAsync();
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenRatingIsMissingForRatingQuestion()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: "ok")
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[0].rating"));
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenRatingIsGivenForTextQuestion()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 4),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, 5, "ok")
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[2].rating"));
            await AssertNothingSavedAsync();
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public async Task Submit_Throws_Validation_WhenTextIsEmptyOrWhitespace(string? text)
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 4),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: text)
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[2].text"));
            await AssertNothingSavedAsync();
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenTextIsLongerThan1000()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 4),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: new string('a', 1001))
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[2].text"));
        }

        [Fact]
        public async Task Submit_Throws_Validation_WhenTextIsGivenForRatingQuestion()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 4, "зайвий текст"),
            new AnswerRequest(2, 4),
            new AnswerRequest(3, Text: "ok")
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[0].text"));
            await AssertNothingSavedAsync();
        }

        [Fact]
        public async Task Submit_ReportsAllErrorsAtOnce()
        {
            var request = new SubmitAnswersRequest(
            [
                new AnswerRequest(1, 7),
                new AnswerRequest(3, Text: "   ")
            ]);

            var ex = await Assert.ThrowsAsync<ValidationException>(() => svc.SubmitAsync(3, 1, request));

            Assert.True(ex.Errors.ContainsKey("answers[0].rating"));
            Assert.True(ex.Errors.ContainsKey("answers[1].text"));
            Assert.True(ex.Errors.ContainsKey("answers"));
            await AssertNothingSavedAsync();
        }
    }
}
