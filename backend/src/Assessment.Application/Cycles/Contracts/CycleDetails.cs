using Assessment.Domain.Enums;

namespace Assessment.Application.Cycles.Contracts
{
    public record CycleDetails(int Id, string Name, int TemplateId, string TemplateName, CycleStatus Status);
}
