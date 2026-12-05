using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Cycles
{
    public record CycleAssignmentItem(int Id, string ReviewerName, string RevieweeName, Relation Relation, bool IsSubmitted);
}
