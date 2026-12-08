using System.ComponentModel.DataAnnotations;

namespace Assessment.Application.Assignments.Contracts
{
    public record SubmitAnswersRequest([Required] List<AnswerRequest> Answers);
}
