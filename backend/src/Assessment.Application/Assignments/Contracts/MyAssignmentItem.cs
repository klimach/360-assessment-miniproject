using Assessment.Domain.Enums;

namespace Assessment.Application.Assignments.Contracts
{
    public record MyAssignmentItem(
        int Id, string CycleName, string RevieweeName, Relation Relation, bool IsSubmitted);
}
