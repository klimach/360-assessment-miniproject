using Assessment.Domain.Entities;

namespace Assessment.Application.Reports
{
    public record ReportInput(
        IReadOnlyList<Question> Questions,
        IReadOnlyDictionary<int, string> CompetencyNames,
        IReadOnlyList<Assignment> Assignments,
        IReadOnlyList<Answer> Answers);
}
