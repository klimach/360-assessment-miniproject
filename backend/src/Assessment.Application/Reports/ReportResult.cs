using Assessment.Application.Reports.Contracts;
namespace Assessment.Application.Reports
{
    public record ReportResult(
        IReadOnlyList<CompetencyScore> Competencies,
        IReadOnlyList<TextAnswerGroup> TextAnswers,
        IReadOnlyList<SelfTextAnswer> SelfTextAnswers);
}
