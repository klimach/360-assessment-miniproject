using Assessment.Application.Cycles;
using Assessment.Application.Cycles.Contracts;
using Assessment.Application.Reports.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Assessment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assessment.Infrastructure.Repositories
{
    public class CycleRepository(AppDbContext db) : ICycleRepository
    {
        public Task<List<CycleListItem>> ListAsync(CancellationToken ct = default) =>
            db.Cycles
                .AsNoTracking()
                .OrderByDescending(c => c.Id)
                .Select(c => new CycleListItem(
                    c.Id,
                    c.Name,
                    db.Templates.Where(t => t.Id == c.TemplateId).Select(t => t.Name).First(),
                    c.Status))
                .ToListAsync(ct);

        public Task<CycleDetails?> GetDetailsAsync(int id, CancellationToken ct = default) =>
            db.Cycles
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new CycleDetails(
                    c.Id,
                    c.Name,
                    c.TemplateId,
                    db.Templates.Where(t => t.Id == c.TemplateId).Select(t => t.Name).First(),
                    c.Status))
                .FirstOrDefaultAsync(ct);

        public Task<Cycle?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.Cycles.FirstOrDefaultAsync(c => c.Id == id, ct);

        public Task<bool> AnyActiveExceptAsync(int id, CancellationToken ct = default) =>
            db.Cycles.AnyAsync(c => c.Status == CycleStatus.Active && c.Id != id, ct);

        public Task<bool> IsTemplateInUseAsync(int templateId, CancellationToken ct = default) =>
            db.Cycles.AnyAsync(
                c => c.TemplateId == templateId
                     && (c.Status == CycleStatus.Active || c.Status == CycleStatus.Closed), ct);

        public Task<List<MyReportItem>> ListClosedForRevieweeAsync(int revieweeId, CancellationToken ct = default) =>
            db.Cycles
                .AsNoTracking()
                .Where(c => c.Status == CycleStatus.Closed
                            && db.Assignments.Any(a => a.CycleId == c.Id && a.RevieweeId == revieweeId))
                .OrderByDescending(c => c.Id)
                .Select(c => new MyReportItem(c.Id, c.Name))
                .ToListAsync(ct);

        public void Add(Cycle cycle) => db.Cycles.Add(cycle);
    }
}
