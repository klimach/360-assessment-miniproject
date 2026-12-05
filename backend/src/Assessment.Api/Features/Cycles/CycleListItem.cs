using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Cycles
{
    public record CycleListItem(int Id, string Name, string TemplateName, CycleStatus Status);
}
