using Assessment.Application.Templates;
using Assessment.Application.Templates.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Assessment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assessment.Infrastructure.Repositories
{
    public class TemplateRepository(AppDbContext db) : ITemplateRepository
    {
        public Task<List<TemplateListItem>> ListAsync(CancellationToken ct = default) =>
            db.Templates
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Select(t => new TemplateListItem(
                    t.Id, t.Name, db.Questions.Count(q => q.TemplateId == t.Id)))
                .ToListAsync(ct);

        public Task<Template?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.Templates.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

        public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
            db.Templates.AnyAsync(t => t.Id == id, ct);

        public Task<List<QuestionResponse>> GetQuestionResponsesAsync(int templateId, CancellationToken ct = default) =>
            db.Questions
                .AsNoTracking()
                .Where(q => q.TemplateId == templateId)
                .OrderBy(q => q.Order)
                .Select(q => new QuestionResponse(
                    q.Id, q.Order, q.Type, q.CompetencyId,
                    db.Competencies.Where(c => c.Id == q.CompetencyId).Select(c => c.Name).FirstOrDefault(),
                    q.Text))
                .ToListAsync(ct);

        public Task<List<Question>> GetQuestionsAsync(int templateId, CancellationToken ct = default) =>
            db.Questions.AsNoTracking().Where(q => q.TemplateId == templateId).ToListAsync(ct);

        public Task<Question?> GetQuestionAsync(int templateId, int questionId, CancellationToken ct = default) =>
            db.Questions.FirstOrDefaultAsync(q => q.Id == questionId && q.TemplateId == templateId, ct);

        public Task<bool> HasRatingQuestionAsync(int templateId, CancellationToken ct = default) =>
            db.Questions.AnyAsync(q => q.TemplateId == templateId && q.Type == QuestionType.Rating, ct);

        public async Task<int> GetMaxQuestionOrderAsync(int templateId, CancellationToken ct = default) =>
            await db.Questions
                .Where(q => q.TemplateId == templateId)
                .MaxAsync(q => (int?)q.Order, ct) ?? 0;

        public void Add(Template template) => db.Templates.Add(template);

        public void AddQuestion(Question question) => db.Questions.Add(question);

        public void RemoveQuestion(Question question) => db.Questions.Remove(question);
    }
}
