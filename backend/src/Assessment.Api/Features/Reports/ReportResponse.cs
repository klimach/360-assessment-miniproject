namespace Assessment.Api.Features.Reports
{
    public record ReportResponse(
        string CycleName,
        string RevieweeName,
        IReadOnlyList<CompetencyScore> Competencies,
        IReadOnlyList<TextAnswerGroup> TextAnswers,
        IReadOnlyList<SelfTextAnswer> SelfTextAnswers);
}
