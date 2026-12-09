namespace Assessment.Application.Reports.Contracts
{
    public record TextAnswerGroup(string Question, IReadOnlyList<string> Answers);
}
