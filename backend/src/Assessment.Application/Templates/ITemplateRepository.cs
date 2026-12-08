using Assessment.Application.Templates.Contracts;
using Assessment.Domain.Entities;

namespace Assessment.Application.Templates
{
    public interface ITemplateRepository
    {
        Task<List<TemplateListItem>> ListAsync(CancellationToken ct = default);
        Task<Template?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<bool> ExistsAsync(int id, CancellationToken ct = default);
        Task<List<QuestionResponse>> GetQuestionResponsesAsync(int templateId, CancellationToken ct = default);
        Task<List<Question>> GetQuestionsAsync(int templateId, CancellationToken ct = default);
        Task<Question?> GetQuestionAsync(int templateId, int questionId, CancellationToken ct = default);
        Task<bool> HasRatingQuestionAsync(int templateId, CancellationToken ct = default);
        Task<int> GetMaxQuestionOrderAsync(int templateId, CancellationToken ct = default);
        void Add(Template template);
        void AddQuestion(Question question);
        void RemoveQuestion(Question question);
    }
}
