using Assessment.Api.Common.Errors;
using Assessment.Api.Data;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Assessment.Api.Features.Templates
{
    public class TemplateService(AppDbContext db)
    {
        public const int MaxTemplateNameLength = 200;
        public const int MaxQuestionTextLength = 500;

        public async Task<List<TemplateListItem>> GetAllAsync(CancellationToken ct = default) =>
            await db.Templates
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Select(t => new TemplateListItem(
                    t.Id, t.Name, db.Questions.Count(q => q.TemplateId == t.Id)))
                .ToListAsync(ct);

        public async Task<TemplateDetails> GetAsync(int id, CancellationToken ct = default)
        {
            var template = await db.Templates.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct)
                ?? throw new NotFoundException($"Template {id} was not found.");

            var questions = await db.Questions
                .AsNoTracking()
                .Where(q => q.TemplateId == id)
                .OrderBy(q => q.Order)
                .ToListAsync(ct);

            var competencyIds = questions
                .Where(q => q.CompetencyId is not null)
                .Select(q => q.CompetencyId!.Value)
                .Distinct()
                .ToList();

            var names = await db.Competencies
                .AsNoTracking()
                .Where(c => competencyIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

            return new TemplateDetails(
                template.Id,
                template.Name,
                questions.Select(q => ToResponse(q, q.CompetencyId is { } cid ? names.GetValueOrDefault(cid) : null)).ToList());
        }

        public async Task<TemplateDetails> CreateAsync(CreateTemplateRequest request, CancellationToken ct = default)
        {
            var name = request.Name?.Trim() ?? string.Empty;

            if (name.Length == 0)
                throw new ValidationException("Name", "Name is required.");
            if (name.Length > MaxTemplateNameLength)
                throw new ValidationException("Name", $"Name must not exceed {MaxTemplateNameLength} characters.");

            var template = new Template { Name = name };
            db.Templates.Add(template);
            await db.SaveChangesAsync(ct);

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

                    var competency = await db.Competencies
                        .AsNoTracking()
                        .FirstOrDefaultAsync(c => c.Id == request.CompetencyId, ct)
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

            var maxOrder = await db.Questions
                .Where(q => q.TemplateId == templateId)
                .MaxAsync(q => (int?)q.Order, ct) ?? 0;

            var question = new Question
            {
                TemplateId = templateId,
                Order = maxOrder + 1,
                Type = request.Type.Value,
                CompetencyId = request.CompetencyId,
                Text = text
            };
            db.Questions.Add(question);

            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new ConflictException("The template was modified concurrently. Please try again.");
            }

            return ToResponse(question, competencyName);
        }

        public async Task DeleteQuestionAsync(int templateId, int questionId, CancellationToken ct = default)
        {
            await EnsureTemplateExistsAsync(templateId, ct);

            var question = await db.Questions
                .FirstOrDefaultAsync(q => q.Id == questionId && q.TemplateId == templateId, ct)
                ?? throw new NotFoundException($"Question {questionId} was not found in template {templateId}.");

            await EnsureTemplateEditableAsync(templateId, ct);

            db.Questions.Remove(question);
            await db.SaveChangesAsync(ct);
        }

        private async Task EnsureTemplateExistsAsync(int templateId, CancellationToken ct)
        {
            if (!await db.Templates.AnyAsync(t => t.Id == templateId, ct))
                throw new NotFoundException($"Template {templateId} was not found.");
        }

        private async Task EnsureTemplateEditableAsync(int templateId, CancellationToken ct)
        {
            var inUse = await db.Cycles.AnyAsync(
                c => c.TemplateId == templateId
                     && (c.Status == CycleStatus.Active || c.Status == CycleStatus.Closed), ct);

            if (inUse)
                throw new ConflictException(
                    "The template is used in an Active or Closed cycle and cannot be modified.");
        }

        private static QuestionResponse ToResponse(Question q, string? competencyName) =>
            new(q.Id, q.Order, q.Type, q.CompetencyId, competencyName, q.Text);
    }
}
