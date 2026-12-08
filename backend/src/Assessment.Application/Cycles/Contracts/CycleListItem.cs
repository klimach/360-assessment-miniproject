using Assessment.Domain.Enums;

namespace Assessment.Application.Cycles.Contracts
{
    public record CycleListItem(int Id, string Name, string TemplateName, CycleStatus Status);
}
