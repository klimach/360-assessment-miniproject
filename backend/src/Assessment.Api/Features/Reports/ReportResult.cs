namespace Assessment.Api.Features.Reports
{
    public record ReportResult(
        IReadOnlyList<CompetencyScore> Competencies,
        IReadOnlyList<TextAnswerGroup> TextAnswers,
        IReadOnlyList<SelfTextAnswer> SelfTextAnswers);
}
