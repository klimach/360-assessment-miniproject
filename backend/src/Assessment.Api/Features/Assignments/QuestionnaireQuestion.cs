using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Assignments
{
    public record QuestionnaireQuestion(
        int Id, int Order, QuestionType Type, string? CompetencyName, string Text);
}
