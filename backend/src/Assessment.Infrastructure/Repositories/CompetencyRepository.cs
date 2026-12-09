using Assessment.Application.Competencies;
using Assessment.Domain.Entities;
using Assessment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assessment.Infrastructure.Repositories
{
    public class CompetencyRepository(AppDbContext db) : ICompetencyRepository
    {
        public Task<List<Competency>> GetAllAsync(CancellationToken ct = default) =>
            db.Competencies.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

        public Task<Competency?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.Competencies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

        public Task<Dictionary<int, string>> GetNamesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
            db.Competencies
                .AsNoTracking()
                .Where(c => ids.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        public Task<bool> NameExistsAsync(string name, CancellationToken ct = default)
        {
            var lower = name.ToLowerInvariant();
            return db.Competencies.AnyAsync(c => c.Name.ToLower() == lower, ct);
        }

        public void Add(Competency competency) => db.Competencies.Add(competency);
    }
}
