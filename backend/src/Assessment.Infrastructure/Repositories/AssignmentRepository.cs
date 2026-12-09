using Assessment.Application.Assignments;
using Assessment.Application.Assignments.Contracts;
using Assessment.Application.Cycles.Contracts;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Assessment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assessment.Infrastructure.Repositories
{
    public class AssignmentRepository(AppDbContext db) : IAssignmentRepository
    {
        public Task<Assignment?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.Assignments.FirstOrDefaultAsync(a => a.Id == id, ct);

        public Task<List<MyAssignmentItem>> ListActiveForReviewerAsync(int reviewerId, CancellationToken ct = default) =>
            db.Assignments
                .AsNoTracking()
                .Where(a => a.ReviewerId == reviewerId
                            && db.Cycles.Any(c => c.Id == a.CycleId && c.Status == CycleStatus.Active))
                .OrderBy(a => a.Id)
                .Select(a => new MyAssignmentItem(
                    a.Id,
                    db.Cycles.Where(c => c.Id == a.CycleId).Select(c => c.Name).First(),
                    db.Employees.Where(e => e.Id == a.RevieweeId).Select(e => e.FullName).First(),
                    a.Relation,
                    a.SubmittedAt != null))
                .ToListAsync(ct);

        public Task<List<CycleAssignmentItem>> ListForCycleAsync(int cycleId, CancellationToken ct = default) =>
            db.Assignments
                .AsNoTracking()
                .Where(a => a.CycleId == cycleId)
                .OrderBy(a => a.Id)
                .Select(a => new CycleAssignmentItem(
                    a.Id,
                    db.Employees.Where(e => e.Id == a.ReviewerId).Select(e => e.FullName).First(),
                    db.Employees.Where(e => e.Id == a.RevieweeId).Select(e => e.FullName).First(),
                    a.Relation,
                    a.SubmittedAt != null))
                .ToListAsync(ct);

        public Task<List<Assignment>> GetForRevieweeAsync(int cycleId, int revieweeId, CancellationToken ct = default) =>
            db.Assignments
                .AsNoTracking()
                .Where(a => a.CycleId == cycleId && a.RevieweeId == revieweeId)
                .ToListAsync(ct);

        public Task<List<Answer>> GetAnswersAsync(IReadOnlyCollection<int> assignmentIds, CancellationToken ct = default) =>
            db.Answers
                .AsNoTracking()
                .Where(a => assignmentIds.Contains(a.AssignmentId))
                .ToListAsync(ct);

        public void AddRange(IEnumerable<Assignment> assignments) => db.Assignments.AddRange(assignments);

        public void AddAnswers(IEnumerable<Answer> answers) => db.Answers.AddRange(answers);
    }
}
