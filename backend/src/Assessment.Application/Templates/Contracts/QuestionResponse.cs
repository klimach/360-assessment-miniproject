using Assessment.Domain.Enums;

namespace Assessment.Application.Templates.Contracts
{
    public record QuestionResponse(
        int Id, int Order, QuestionType Type, int? CompetencyId, string? CompetencyName, string Text);
}
