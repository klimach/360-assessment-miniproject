using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Cycles
{
    public record CycleAssignmentsResponse(
        int CycleId,
        CycleStatus Status,
        int ProgressPercent,
        List<CycleAssignmentItem> Assignments);
}
