using Assessment.Domain.Enums;

namespace Assessment.Api.Features.Cycles
{
    public record CycleDetails(int Id, string Name, int TemplateId, string TemplateName, CycleStatus Status);
}
