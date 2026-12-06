using System.ComponentModel.DataAnnotations;

namespace Assessment.Api.Features.Assignments
{
    public record SubmitAnswersRequest([Required] List<AnswerRequest> Answers);
}
