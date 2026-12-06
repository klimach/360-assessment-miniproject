using Assessment.Domain.Entities;

namespace Assessment.Api.Features.Reports
{
    public record ReportInput(
        IReadOnlyList<Question> Questions,
        IReadOnlyDictionary<int, string> CompetencyNames,
        IReadOnlyList<Assignment> Assignments,
        IReadOnlyList<Answer> Answers);
}
