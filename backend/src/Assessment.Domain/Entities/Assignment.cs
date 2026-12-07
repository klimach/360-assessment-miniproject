using Assessment.Domain.Enums;

namespace Assessment.Domain.Entities
{
    public class Assignment
    {
        public int Id { get; set; }
        public int CycleId { get; set; }
        public int ReviewerId { get; set; }
        public int RevieweeId { get; set; }
        public Relation Relation { get; set; }
        public DateTime? SubmittedAt { get; set; }
    }
}
