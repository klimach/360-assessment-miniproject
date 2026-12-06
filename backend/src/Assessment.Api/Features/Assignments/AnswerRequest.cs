namespace Assessment.Api.Features.Assignments
{
    public record AnswerRequest(int QuestionId, decimal? Rating = null, string? Text = null);
}
