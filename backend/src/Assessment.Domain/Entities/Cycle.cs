using Assessment.Domain.Enums;

namespace Assessment.Domain.Entities
{
    public class Cycle
    {
        public int Id {  get; set; }
        public string Name { get; set; } = null!;
        public int TemplateId {  get; set; }
        public CycleStatus Status { get; set; } = CycleStatus.Draft;
    }
}
