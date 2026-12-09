using Assessment.Domain.Entities;

namespace Assessment.Application.Competencies
{
    public interface ICompetencyRepository
    {
        Task<List<Competency>> GetAllAsync(CancellationToken ct = default);
        Task<Competency?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<Dictionary<int, string>> GetNamesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
        Task<bool> NameExistsAsync(string name, CancellationToken ct = default);
        void Add(Competency competency);
    }
}
