using Assessment.Domain.Enums;

namespace Assessment.Application.Cycles.Contracts
{
    public record CycleAssignmentsResponse(
        int CycleId,
        CycleStatus Status,
        int ProgressPercent,
        List<CycleAssignmentItem> Assignments);
}
