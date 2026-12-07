using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Assignments
{
    public record MyAssignmentItem(
        int Id, string CycleName, string RevieweeName, Relation Relation, bool IsSubmitted);
}
