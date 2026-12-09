using Assessment.Domain.Enums;

namespace Assessment.Application.Assignments.Contracts
{
    public record Questionnaire(
        int Id, string RevieweeName, Relation Relation, bool IsSubmitted, List<QuestionnaireQuestion> Questions);
}
