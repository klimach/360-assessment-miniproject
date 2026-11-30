namespace Assessment.Domain.Entities
{
    public class Answer
    {
        public int Id { get; set; }
        public int AssignmentId {  get; set; }
        public int QuestionId {  get; set; }
        public int? Rating { get; set; }
        public string? Text {  get; set; }
    }
}
