namespace Assessment.Application.Templates.Contracts
{
    public record TemplateDetails(int Id, string Name, List<QuestionResponse> Questions);
}
