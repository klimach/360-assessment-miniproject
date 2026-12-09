using Assessment.Infrastructure.Repositories;
using Assessment.Application.Common.Exceptions;
using Assessment.Infrastructure.Persistence;
using Assessment.Application.Reports;
using Assessment.Application.Reports.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Assessment.UnitTests.Reports
{
    public class ReportServiceTests
    {
        private const int Svitlana = 1;
        private const int Olena = 2;
        private const int Andrii = 3;
        private const int Maria = 4;
        private const int Ivan = 5;

        private const int ClosedCycle = 1;
        private const int ActiveCycle = 2;

        private readonly AppDbContext db;
        private readonly ReportService svc;

        public ReportServiceTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            db = new AppDbContext(options);
            svc = new ReportService(
                new CycleRepository(db), new AssignmentRepository(db), new EmployeeRepository(db),
                new TemplateRepository(db), new CompetencyRepository(db), new ReportCalculator());

            db.Employees.AddRange(
                new Employee { Id = Svitlana, FullName = "Світлана", Email = "svitlana@test.com", PasswordHash = "hash", IsAdmin = true },
                new Employee { Id = Olena, FullName = "Олена", Email = "olena@test.com", PasswordHash = "hash" },
                new Employee { Id = Andrii, FullName = "Андрій", Email = "andrii@test.com", PasswordHash = "hash", ManagerId = Olena },
                new Employee { Id = Maria, FullName = "Марія", Email = "maria@test.com", PasswordHash = "hash", ManagerId = Olena },
                new Employee { Id = Ivan, FullName = "Іван", Email = "ivan@test.com", PasswordHash = "hash", ManagerId = Olena });
            db.Competencies.AddRange(
                new Competency { Id = 1, Name = "Комунікація" },
                new Competency { Id = 2, Name = "Відповідальність" });
            db.Templates.Add(new Template { Id = 1, Name = "Базова анкета" });
            db.Questions.AddRange(
                new Question { Id = 1, TemplateId = 1, Order = 1, Type = QuestionType.Rating, CompetencyId = 1, Text = "Комунікація?" },
                new Question { Id = 2, TemplateId = 1, Order = 2, Type = QuestionType.Rating, CompetencyId = 2, Text = "Відповідальність?" },
                new Question { Id = 3, TemplateId = 1, Order = 3, Type = QuestionType.Text, Text = "Що покращити?" });
            db.Cycles.AddRange(
                new Cycle { Id = ClosedCycle, Name = "Весна 2026", TemplateId = 1, Status = CycleStatus.Closed },
                new Cycle { Id = ActiveCycle, Name = "Осінь 2026", TemplateId = 1, Status = CycleStatus.Active });

            AddSubmitted(1, ClosedCycle, Andrii, Relation.Self, 4, 5, "Самооцінка");
            AddSubmitted(2, ClosedCycle, Olena, Relation.Manager, 3, 4, "Від керівника");
            AddSubmitted(3, ClosedCycle, Maria, Relation.Peer, 4, 4, "Від Марії");
            AddSubmitted(4, ClosedCycle, Ivan, Relation.Peer, 5, 4, "Від Івана");
            db.Assignments.Add(new Assignment { Id = 5, CycleId = ActiveCycle, ReviewerId = Andrii, RevieweeId = Andrii, Relation = Relation.Self });
            db.Assignments.Add(new Assignment { Id = 6, CycleId = ActiveCycle, ReviewerId = Maria, RevieweeId = Maria, Relation = Relation.Self });
            db.SaveChanges();
        }

        private void AddSubmitted(int id, int cycleId, int reviewerId, Relation relation, int communication, int responsibility, string text)
        {
            db.Assignments.Add(new Assignment
            {
                Id = id,
                CycleId = cycleId,
                ReviewerId = reviewerId,
                RevieweeId = Andrii,
                Relation = relation,
                SubmittedAt = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc)
            });
            db.Answers.AddRange(
                new Answer { AssignmentId = id, QuestionId = 1, Rating = communication },
                new Answer { AssignmentId = id, QuestionId = 2, Rating = responsibility },
                new Answer { AssignmentId = id, QuestionId = 3, Text = text });
        }

        [Fact]
        public async Task Get_OwnReport_ReturnsNamesAndCalculatedValues()
        {
            var report = await svc.GetAsync(Andrii, false, ClosedCycle, Andrii);

            Assert.Equal("Весна 2026", report.CycleName);
            Assert.Equal("Андрій", report.RevieweeName);
            Assert.Equal(["Відповідальність", "Комунікація"], report.Competencies.Select(c => c.Name));
            Assert.Equal(4.0m, report.Competencies.Single(c => c.Name == "Комунікація").Overall);
            Assert.Equal(["Від Івана", "Від керівника", "Від Марії"], report.TextAnswers.Single().Answers);
            Assert.Equal("Самооцінка", report.SelfTextAnswers.Single().Answer);
        }

        [Fact]
        public async Task Get_Admin_CanViewAnyReport()
        {
            var report = await svc.GetAsync(Svitlana, true, ClosedCycle, Andrii);

            Assert.Equal("Андрій", report.RevieweeName);
        }

        [Fact]
        public async Task Get_SomeoneElsesReport_ThrowsForbidden()
        {
            await Assert.ThrowsAsync<ForbiddenException>(() => svc.GetAsync(Maria, false, ClosedCycle, Andrii));
        }

        [Fact]
        public async Task Get_ForbiddenIsCheckedBeforeNotFound()
        {
            await Assert.ThrowsAsync<ForbiddenException>(() => svc.GetAsync(Maria, false, 999, Andrii));
        }

        [Fact]
        public async Task Get_NonParticipant_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.GetAsync(Svitlana, true, ClosedCycle, Svitlana));
        }

        [Fact]
        public async Task Get_UnknownCycle_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.GetAsync(Svitlana, true, 999, Andrii));
        }

        [Fact]
        public async Task Get_NotFoundIsCheckedBeforeConflict()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.GetAsync(Svitlana, true, ActiveCycle, Olena));
        }

        [Fact]
        public async Task Get_ActiveCycle_ThrowsConflict()
        {
            await Assert.ThrowsAsync<ConflictException>(() => svc.GetAsync(Andrii, false, ActiveCycle, Andrii));
        }

        [Fact]
        public async Task GetMy_ReturnsOnlyClosedCyclesWhereEmployeeWasReviewee()
        {
            Assert.Equal([new MyReportItem(ClosedCycle, "Весна 2026")], await svc.GetMyAsync(Andrii));
            Assert.Empty(await svc.GetMyAsync(Maria));
            Assert.Empty(await svc.GetMyAsync(Svitlana));
        }
    }
}
