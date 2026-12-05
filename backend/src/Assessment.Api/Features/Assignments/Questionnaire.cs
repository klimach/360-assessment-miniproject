using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Assignments
{
    public record Questionnaire(
        int Id, string RevieweeName, Relation Relation, bool IsSubmitted, List<QuestionnaireQuestion> Questions);
}
