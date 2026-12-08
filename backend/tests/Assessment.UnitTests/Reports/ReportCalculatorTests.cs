using Assessment.Application.Reports;
using Assessment.Application.Reports.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;

namespace Assessment.UnitTests.Reports
{
    public class ReportCalculatorTests
    {
        private const int Communication = 1;
        private const int Responsibility = 2;
        private const int Leadership = 3;

        private const int CommunicationQuestion = 1;
        private const int ResponsibilityQuestion = 2;
        private const int ImproveQuestion = 3;

        private const int Olena = 2;
        private const int Andrii = 3;
        private const int Maria = 4;
        private const int Ivan = 5;

        private const string ImproveText = "Що людині варто покращити?";

        private readonly ReportCalculator calculator = new();
        private readonly List<Question> questions =
        [
            new() { Id = CommunicationQuestion, Order = 1, Type = QuestionType.Rating, CompetencyId = Communication, Text = "Комунікація?" },
            new() { Id = ResponsibilityQuestion, Order = 2, Type = QuestionType.Rating, CompetencyId = Responsibility, Text = "Відповідальність?" },
            new() { Id = ImproveQuestion, Order = 3, Type = QuestionType.Text, Text = ImproveText }
        ];
        private readonly Dictionary<int, string> competencyNames = new()
        {
            [Communication] = "Комунікація",
            [Responsibility] = "Відповідальність",
            [Leadership] = "Лідерство"
        };
        private readonly List<Assignment> assignments = [];
        private readonly List<Answer> answers = [];

        private void Submitted(int reviewerId, Relation relation, int communication, int responsibility, string? text = null)
        {
            var assignment = Pending(reviewerId, relation);
            assignment.SubmittedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

            answers.Add(new Answer { AssignmentId = assignment.Id, QuestionId = CommunicationQuestion, Rating = communication });
            answers.Add(new Answer { AssignmentId = assignment.Id, QuestionId = ResponsibilityQuestion, Rating = responsibility });
            answers.Add(new Answer { AssignmentId = assignment.Id, QuestionId = ImproveQuestion, Text = text ?? $"Відповідь {reviewerId}" });
        }

        private Assignment Pending(int reviewerId, Relation relation)
        {
            var assignment = new Assignment
            {
                Id = assignments.Count + 1,
                CycleId = 1,
                ReviewerId = reviewerId,
                RevieweeId = Andrii,
                Relation = relation
            };
            assignments.Add(assignment);
            return assignment;
        }

        private ReportResult Calculate() =>
            calculator.Calculate(new ReportInput(questions, competencyNames, assignments, answers));

        private static CompetencyScore Competency(ReportResult report, string name) =>
            report.Competencies.Single(c => c.Name == name);

        private void ControlExample()
        {
            Submitted(Andrii, Relation.Self, 4, 5, "Самооцінка");
            Submitted(Olena, Relation.Manager, 3, 4, "Від керівника");
            Submitted(Maria, Relation.Peer, 4, 4, "Від колеги Марії");
            Submitted(Ivan, Relation.Peer, 5, 4, "Від колеги Івана");
        }

        [Fact]
        public void Calculate_ControlExample_ReturnsExpectedValues()
        {
            ControlExample();

            var report = Calculate();

            Assert.Equal(["Відповідальність", "Комунікація"], report.Competencies.Select(c => c.Name));

            var responsibility = Competency(report, "Відповідальність");
            Assert.Equal(new GroupScore(GroupStatus.Shown, 5.0m), responsibility.Self);
            Assert.Equal(new GroupScore(GroupStatus.Shown, 4.0m), responsibility.Manager);
            Assert.Equal(new GroupScore(GroupStatus.Shown, 4.0m), responsibility.Peer);
            Assert.Equal(new GroupScore(GroupStatus.NotApplicable, null), responsibility.Subordinate);
            Assert.Equal(4.0m, responsibility.Overall);

            var communication = Competency(report, "Комунікація");
            Assert.Equal(new GroupScore(GroupStatus.Shown, 4.0m), communication.Self);
            Assert.Equal(new GroupScore(GroupStatus.Shown, 3.0m), communication.Manager);
            Assert.Equal(new GroupScore(GroupStatus.Shown, 4.5m), communication.Peer);
            Assert.Equal(new GroupScore(GroupStatus.NotApplicable, null), communication.Subordinate);
            Assert.Equal(4.0m, communication.Overall);
        }

        [Fact]
        public void Calculate_OverallIsAverageOfIndividualRatings_NotOfGroupAverages()
        {
            ControlExample();

            var overall = Competency(Calculate(), "Комунікація").Overall;

            Assert.Equal(4.0m, overall);
            Assert.NotEqual(3.8m, overall);
        }

        [Fact]
        public void Calculate_SingleSubmittedSubordinate_IsInsufficient_AndOverallIsNullWithoutManager()
        {
            Submitted(Olena, Relation.Self, 4, 4, "Самооцінка Олени");
            Submitted(Andrii, Relation.Subordinate, 5, 5, "Від підлеглого");
            Pending(Maria, Relation.Subordinate);
            Pending(Ivan, Relation.Subordinate);

            var report = Calculate();

            Assert.All(report.Competencies, c =>
            {
                Assert.Equal(new GroupScore(GroupStatus.InsufficientResponses, null), c.Subordinate);
                Assert.Equal(new GroupScore(GroupStatus.NotApplicable, null), c.Manager);
                Assert.Equal(new GroupScore(GroupStatus.NotApplicable, null), c.Peer);
                Assert.Equal(GroupStatus.Shown, c.Self.Status);
                Assert.Null(c.Overall);
            });
            Assert.Empty(report.TextAnswers);
            Assert.Equal([new SelfTextAnswer(ImproveText, "Самооцінка Олени")], report.SelfTextAnswers);
        }

        [Fact]
        public void Calculate_InsufficientPeers_DoNotAffectOverall_AndTheirTextIsHidden()
        {
            Submitted(Olena, Relation.Manager, 2, 3, "Від керівника");
            Submitted(Maria, Relation.Peer, 5, 5, "Від колеги");
            Pending(Ivan, Relation.Peer);

            var report = Calculate();

            var communication = Competency(report, "Комунікація");
            Assert.Equal(new GroupScore(GroupStatus.InsufficientResponses, null), communication.Peer);
            Assert.Equal(2.0m, communication.Overall);
            Assert.Equal(["Від керівника"], report.TextAnswers.Single().Answers);
        }

        [Fact]
        public void Calculate_PeersWithAssignmentsButNoSubmissions_AreInsufficient()
        {
            Pending(Maria, Relation.Peer);
            Pending(Ivan, Relation.Peer);

            var report = Calculate();

            Assert.All(report.Competencies, c =>
                Assert.Equal(new GroupScore(GroupStatus.InsufficientResponses, null), c.Peer));
        }

        [Fact]
        public void Calculate_UnsubmittedSelfAndManager_AreNotApplicable()
        {
            Pending(Andrii, Relation.Self);
            Pending(Olena, Relation.Manager);

            var report = Calculate();

            Assert.All(report.Competencies, c =>
            {
                Assert.Equal(new GroupScore(GroupStatus.NotApplicable, null), c.Self);
                Assert.Equal(new GroupScore(GroupStatus.NotApplicable, null), c.Manager);
                Assert.Null(c.Overall);
            });
            Assert.Empty(report.SelfTextAnswers);
        }

        [Fact]
        public void Calculate_RoundsMidpointAwayFromZero()
        {
            Submitted(Andrii, Relation.Peer, 3, 3);
            Submitted(Maria, Relation.Peer, 3, 3);
            Submitted(Ivan, Relation.Peer, 3, 3);
            Submitted(Olena, Relation.Peer, 4, 3);

            var communication = Competency(Calculate(), "Комунікація");

            Assert.Equal(3.3m, communication.Peer.Average);
            Assert.Equal(3.3m, communication.Overall);
        }

        [Fact]
        public void Calculate_IgnoresAnswersOfUnsubmittedAssignments()
        {
            ControlExample();
            var pending = Pending(Andrii, Relation.Peer);
            answers.Add(new Answer { AssignmentId = pending.Id, QuestionId = CommunicationQuestion, Rating = 1 });
            answers.Add(new Answer { AssignmentId = pending.Id, QuestionId = ImproveQuestion, Text = "Чернетка" });

            var report = Calculate();

            var communication = Competency(report, "Комунікація");
            Assert.Equal(4.5m, communication.Peer.Average);
            Assert.Equal(4.0m, communication.Overall);
            Assert.DoesNotContain("Чернетка", report.TextAnswers.SelectMany(t => t.Answers));
        }

        [Fact]
        public void Calculate_TextAnswers_AreSortedAlphabetically_WithoutSelf()
        {
            Submitted(Andrii, Relation.Self, 4, 4, "Я б покращив планування");
            Submitted(Olena, Relation.Manager, 4, 4, "Частіше ділитися прогресом");
            Submitted(Maria, Relation.Peer, 4, 4, "Більше документувати");
            Submitted(Ivan, Relation.Peer, 4, 4, "Активніше брати участь у рев'ю");

            var report = Calculate();

            var group = Assert.Single(report.TextAnswers);
            Assert.Equal(ImproveText, group.Question);
            Assert.Equal(
                ["Активніше брати участь у рев'ю", "Більше документувати", "Частіше ділитися прогресом"],
                group.Answers);
            Assert.Equal([new SelfTextAnswer(ImproveText, "Я б покращив планування")], report.SelfTextAnswers);
        }

        [Fact]
        public void Calculate_TextQuestions_FollowQuestionOrder()
        {
            questions.Add(new Question { Id = 4, Order = 0, Type = QuestionType.Text, Text = "Що вдається найкраще?" });
            Submitted(Olena, Relation.Manager, 4, 4, "Покращити");
            answers.Add(new Answer { AssignmentId = 1, QuestionId = 4, Text = "Комунікація" });

            var report = Calculate();

            Assert.Equal(["Що вдається найкраще?", ImproveText], report.TextAnswers.Select(t => t.Question));
        }

        [Fact]
        public void Calculate_IncludesOnlyCompetenciesWithRatingQuestions_SortedByName()
        {
            questions.Add(new Question { Id = 5, Order = 5, Type = QuestionType.Rating, CompetencyId = Leadership, Text = "Лідерство?" });
            ControlExample();

            var report = Calculate();

            Assert.Equal(["Відповідальність", "Комунікація", "Лідерство"], report.Competencies.Select(c => c.Name));
            var leadership = Competency(report, "Лідерство");
            Assert.All([leadership.Self, leadership.Manager, leadership.Peer], s => Assert.Null(s.Average));
            Assert.Null(leadership.Overall);
        }

        [Fact]
        public void Calculate_NoAssignments_ReturnsNotApplicableEverywhere()
        {
            var report = Calculate();

            Assert.Equal(2, report.Competencies.Count);
            Assert.All(report.Competencies, c =>
            {
                Assert.All([c.Self, c.Manager, c.Peer, c.Subordinate],
                    s => Assert.Equal(new GroupScore(GroupStatus.NotApplicable, null), s));
                Assert.Null(c.Overall);
            });
            Assert.Empty(report.TextAnswers);
            Assert.Empty(report.SelfTextAnswers);
        }
    }
}
