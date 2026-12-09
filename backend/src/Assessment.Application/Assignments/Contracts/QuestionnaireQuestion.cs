using Assessment.Domain.Enums;

namespace Assessment.Application.Assignments.Contracts
{
    public record QuestionnaireQuestion(
        int Id, int Order, QuestionType Type, string? CompetencyName, string Text);
}
