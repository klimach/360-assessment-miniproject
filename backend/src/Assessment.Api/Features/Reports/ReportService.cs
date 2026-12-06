using Assessment.Api.Common.Errors;
using Assessment.Api.Data;
using Assessment.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Assessment.Api.Features.Reports
{
    public class ReportService(AppDbContext db, IReportCalculator calculator)
    {
        public async Task<List<MyReportItem>> GetMyAsync(int employeeId, CancellationToken ct = default) =>
            await db.Cycles
                .AsNoTracking()
                .Where(c => c.Status == CycleStatus.Closed
                            && db.Assignments.Any(a => a.CycleId == c.Id && a.RevieweeId == employeeId))
                .OrderByDescending(c => c.Id)
                .Select(c => new MyReportItem(c.Id, c.Name))
                .ToListAsync(ct);

        public async Task<ReportResponse> GetAsync(
            int requesterId, bool requesterIsAdmin, int cycleId, int revieweeId, CancellationToken ct = default)
        {
            if (!requesterIsAdmin && requesterId != revieweeId)
                throw new ForbiddenException("You can only view your own report.");

            var assignments = await db.Assignments
                .AsNoTracking()
                .Where(a => a.CycleId == cycleId && a.RevieweeId == revieweeId)
                .ToListAsync(ct);

            if (assignments.Count == 0)
                throw new NotFoundException($"Employee {revieweeId} was not a participant of cycle {cycleId}.");

            var cycle = await db.Cycles
                .AsNoTracking()
                .Where(c => c.Id == cycleId)
                .Select(c => new { c.Name, c.Status, c.TemplateId })
                .FirstAsync(ct);

            if (cycle.Status != CycleStatus.Closed)
                throw new ConflictException("The report is available only after the cycle is Closed.");

            var revieweeName = await db.Employees
                .AsNoTracking()
                .Where(e => e.Id == revieweeId)
                .Select(e => e.FullName)
                .FirstAsync(ct);

            var questions = await db.Questions
                .AsNoTracking()
                .Where(q => q.TemplateId == cycle.TemplateId)
                .ToListAsync(ct);

            var competencyIds = questions.Where(q => q.CompetencyId is not null).Select(q => q.CompetencyId!.Value).Distinct().ToList();
            var competencyNames = await db.Competencies
                .AsNoTracking()
                .Where(c => competencyIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Name, ct);

            var assignmentIds = assignments.Select(a => a.Id).ToList();
            var answers = await db.Answers
                .AsNoTracking()
                .Where(a => assignmentIds.Contains(a.AssignmentId))
                .ToListAsync(ct);

            var report = calculator.Calculate(new ReportInput(questions, competencyNames, assignments, answers));

            return new ReportResponse(
                cycle.Name, revieweeName, report.Competencies, report.TextAnswers, report.SelfTextAnswers);
        }
    }
}
