using Assessment.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Assessment.Application.Templates.Contracts
{
    public record CreateQuestionRequest(
        [Required] QuestionType? Type,
        [Required, MaxLength(500)] string Text,
        int? CompetencyId = null);
}
