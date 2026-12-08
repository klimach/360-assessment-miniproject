using Assessment.Application.Common.Exceptions;
using Assessment.Application.Common.Persistence;
using Assessment.Application.Competencies;
using Assessment.Application.Cycles;
using Assessment.Application.Templates.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;

namespace Assessment.Application.Templates
{
    public class TemplateService(
        ITemplateRepository templates,
        ICompetencyRepository competencies,
        ICycleRepository cycles,
        IUnitOfWork unitOfWork)
    {
        public const int MaxTemplateNameLength = 200;
        public const int MaxQuestionTextLength = 500;

        public Task<List<TemplateListItem>> GetAllAsync(CancellationToken ct = default) =>
            templates.ListAsync(ct);

        public async Task<TemplateDetails> GetAsync(int id, CancellationToken ct = default)
        {
            var template = await templates.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Template {id} was not found.");

            var questions = await templates.GetQuestionResponsesAsync(id, ct);

            return new TemplateDetails(template.Id, template.Name, questions);
        }

        public async Task<TemplateDetails> CreateAsync(CreateTemplateRequest request, CancellationToken ct = default)
        {
            var name = request.Name?.Trim() ?? string.Empty;

            if (name.Length == 0)
                throw new ValidationException("Name", "Name is required.");
            if (name.Length > MaxTemplateNameLength)
                throw new ValidationException("Name", $"Name must not exceed {MaxTemplateNameLength} characters.");

            var template = new Template { Name = name };
            templates.Add(template);
            await unitOfWork.SaveChangesAsync(ct);

            return new TemplateDetails(template.Id, template.Name, []);
        }

        public async Task<QuestionResponse> AddQuestionAsync(
            int templateId, CreateQuestionRequest request, CancellationToken ct = default)
        {
            await EnsureTemplateExistsAsync(templateId, ct);

            var text = request.Text?.Trim() ?? string.Empty;
            if (text.Length == 0)
                throw new ValidationException("Text", "Text is required.");
            if (text.Length > MaxQuestionTextLength)
                throw new ValidationException("Text", $"Text must not exceed {MaxQuestionTextLength} characters.");

            if (request.Type is null)
                throw new ValidationException("Type", "Type is required.");

            string? competencyName = null;
            switch (request.Type.Value)
            {
                case QuestionType.Rating:
                    if (request.CompetencyId is null)
                        throw new ValidationException("CompetencyId", "A Rating question requires a competency.");

                    var competency = await competencies.GetByIdAsync(request.CompetencyId.Value, ct)
                        ?? throw new ValidationException("CompetencyId", "Competency was not found.");
                    competencyName = competency.Name;
                    break;

                case QuestionType.Text:
                    if (request.CompetencyId is not null)
                        throw new ValidationException("CompetencyId", "A Text question must not have a competency.");
                    break;

                default:
                    throw new ValidationException("Type", "Unknown question type.");
            }

            await EnsureTemplateEditableAsync(templateId, ct);

            var maxOrder = await templates.GetMaxQuestionOrderAsync(templateId, ct);

            var question = new Question
            {
                TemplateId = templateId,
                Order = maxOrder + 1,
                Type = request.Type.Value,
                CompetencyId = request.CompetencyId,
                Text = text
            };
            templates.AddQuestion(question);

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (UniqueConstraintViolationException)
            {
                throw new ConflictException("The template was modified concurrently. Please try again.");
            }

            return ToResponse(question, competencyName);
        }

        public async Task DeleteQuestionAsync(int templateId, int questionId, CancellationToken ct = default)
        {
            await EnsureTemplateExistsAsync(templateId, ct);

            var question = await templates.GetQuestionAsync(templateId, questionId, ct)
                ?? throw new NotFoundException($"Question {questionId} was not found in template {templateId}.");

            await EnsureTemplateEditableAsync(templateId, ct);

            templates.RemoveQuestion(question);
            await unitOfWork.SaveChangesAsync(ct);
        }

        private async Task EnsureTemplateExistsAsync(int templateId, CancellationToken ct)
        {
            if (!await templates.ExistsAsync(templateId, ct))
                throw new NotFoundException($"Template {templateId} was not found.");
        }

        private async Task EnsureTemplateEditableAsync(int templateId, CancellationToken ct)
        {
            if (await cycles.IsTemplateInUseAsync(templateId, ct))
                throw new ConflictException(
                    "The template is used in an Active or Closed cycle and cannot be modified.");
        }

        private static QuestionResponse ToResponse(Question q, string? competencyName) =>
            new(q.Id, q.Order, q.Type, q.CompetencyId, competencyName, q.Text);
    }
}
