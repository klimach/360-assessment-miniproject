namespace Assessment.Api.Features.Templates
{
    public record TemplateDetails(int Id, string Name, List<QuestionResponse> Questions);
}
