using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Templates
{
    public record QuestionResponse(
        int Id, int Order, QuestionType Type, int? CompetencyId, string? CompetencyName, string Text);
}
