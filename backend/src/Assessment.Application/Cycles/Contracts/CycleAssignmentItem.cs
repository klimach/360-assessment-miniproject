using Assessment.Domain.Enums;

namespace Assessment.Application.Cycles.Contracts
{
    public record CycleAssignmentItem(int Id, string ReviewerName, string RevieweeName, Relation Relation, bool IsSubmitted);
}
