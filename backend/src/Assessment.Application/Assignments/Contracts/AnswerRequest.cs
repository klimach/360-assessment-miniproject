namespace Assessment.Application.Assignments.Contracts
{
    public record AnswerRequest(int QuestionId, decimal? Rating = null, string? Text = null);
}
