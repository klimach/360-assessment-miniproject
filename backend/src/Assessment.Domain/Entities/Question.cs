using Assessment.Domain.Enums;

namespace Assessment.Domain.Entities
{
    public class Question
    {
        public int Id { get; set; }
        public int TemplateId { get; set; }
        public int Order { get; set; }
        public QuestionType Type { get; set; }
        public int? CompetencyId { get; set; }
        public string Text { get; set; } = null!;
    }
}
