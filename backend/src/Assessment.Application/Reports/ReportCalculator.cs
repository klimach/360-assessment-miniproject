using Assessment.Application.Reports.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using System.Globalization;

namespace Assessment.Application.Reports
{
    public class ReportCalculator : IReportCalculator
    {
        public const int AnonymityThreshold = 2;

        private static readonly StringComparer TextComparer =
            StringComparer.Create(CultureInfo.GetCultureInfo("uk-UA"), ignoreCase: false);

        public ReportResult Calculate(ReportInput input)
        {
            var statuses = Enum.GetValues<Relation>().ToDictionary(r => r, r => GetStatus(r, input.Assignments));
            var submitted = input.Assignments
                .Where(a => a.SubmittedAt is not null)
                .ToDictionary(a => a.Id, a => a.Relation);
            var questions = input.Questions.ToDictionary(q => q.Id);

            var answers = input.Answers
                .Where(a => submitted.ContainsKey(a.AssignmentId) && questions.ContainsKey(a.QuestionId))
                .Select(a => new GroupedAnswer(submitted[a.AssignmentId], questions[a.QuestionId], a))
                .ToList();

            return new ReportResult(
                BuildCompetencies(input, answers, statuses),
                BuildTextAnswers(input.Questions, answers, statuses),
                BuildSelfTextAnswers(input.Questions, answers));
        }

        private static GroupStatus GetStatus(Relation relation, IReadOnlyList<Assignment> assignments)
        {
            var group = assignments.Where(a => a.Relation == relation).ToList();
            if (group.Count == 0)
                return GroupStatus.NotApplicable;

            var submittedCount = group.Count(a => a.SubmittedAt is not null);

            if (relation is Relation.Peer or Relation.Subordinate)
                return submittedCount < AnonymityThreshold ? GroupStatus.InsufficientResponses : GroupStatus.Shown;

            return submittedCount == 0 ? GroupStatus.NotApplicable : GroupStatus.Shown;
        }

        private static List<CompetencyScore> BuildCompetencies(
            ReportInput input, List<GroupedAnswer> answers, Dictionary<Relation, GroupStatus> statuses)
        {
            var ratings = answers
                .Where(x => x.Question.Type == QuestionType.Rating && x.Answer.Rating is not null)
                .ToList();

            return input.Questions
                .Where(q => q.Type == QuestionType.Rating && q.CompetencyId is not null)
                .Select(q => q.CompetencyId!.Value)
                .Distinct()
                .Select(id => (Id: id, Name: input.CompetencyNames[id]))
                .OrderBy(c => c.Name, TextComparer)
                .Select(c =>
                {
                    var competencyRatings = ratings.Where(x => x.Question.CompetencyId == c.Id).ToList();

                    GroupScore Score(Relation relation) =>
                        statuses[relation] == GroupStatus.Shown
                            ? new GroupScore(GroupStatus.Shown, Average(competencyRatings.Where(x => x.Relation == relation)))
                            : new GroupScore(statuses[relation], null);

                    var overall = Average(competencyRatings.Where(x =>
                        x.Relation != Relation.Self && statuses[x.Relation] == GroupStatus.Shown));

                    return new CompetencyScore(
                        c.Name,
                        Score(Relation.Self),
                        Score(Relation.Manager),
                        Score(Relation.Peer),
                        Score(Relation.Subordinate),
                        overall);
                })
                .ToList();
        }

        private static List<TextAnswerGroup> BuildTextAnswers(
            IReadOnlyList<Question> questions, List<GroupedAnswer> answers, Dictionary<Relation, GroupStatus> statuses) =>
            questions
                .Where(q => q.Type == QuestionType.Text)
                .OrderBy(q => q.Order)
                .Select(q => new TextAnswerGroup(
                    q.Text,
                    answers
                        .Where(x => x.Question.Id == q.Id
                                    && x.Relation != Relation.Self
                                    && statuses[x.Relation] == GroupStatus.Shown
                                    && !string.IsNullOrWhiteSpace(x.Answer.Text))
                        .Select(x => x.Answer.Text!)
                        .OrderBy(t => t, TextComparer)
                        .ToList()))
                .Where(g => g.Answers.Count > 0)
                .ToList();

        private static List<SelfTextAnswer> BuildSelfTextAnswers(
            IReadOnlyList<Question> questions, List<GroupedAnswer> answers) =>
            questions
                .Where(q => q.Type == QuestionType.Text)
                .OrderBy(q => q.Order)
                .SelectMany(q => answers
                    .Where(x => x.Question.Id == q.Id
                                && x.Relation == Relation.Self
                                && !string.IsNullOrWhiteSpace(x.Answer.Text))
                    .Select(x => new SelfTextAnswer(q.Text, x.Answer.Text!)))
                .ToList();

        private static decimal? Average(IEnumerable<GroupedAnswer> answers)
        {
            var values = answers.Select(x => x.Answer.Rating!.Value).ToList();
            if (values.Count == 0)
                return null;

            return Math.Round((decimal)values.Sum() / values.Count, 1, MidpointRounding.AwayFromZero);
        }

        private sealed record GroupedAnswer(Relation Relation, Question Question, Answer Answer);
    }
}
