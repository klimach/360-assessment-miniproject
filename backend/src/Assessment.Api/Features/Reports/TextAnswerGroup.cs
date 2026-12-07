namespace Assessment.Api.Features.Reports
{
    public record TextAnswerGroup(string Question, IReadOnlyList<string> Answers);
}
