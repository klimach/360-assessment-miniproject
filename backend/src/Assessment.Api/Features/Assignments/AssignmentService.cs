using Assessment.Api.Common.Errors;
using Assessment.Api.Data;
using Assessment.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Assessment.Api.Features.Assignments
{
    public class AssignmentService(AppDbContext db)
    {
        public async Task<List<MyAssignmentItem>> GetMyAsync(int employeeId, CancellationToken ct = default) =>
            await db.Assignments
                .AsNoTracking()
                .Where(a => a.ReviewerId == employeeId
                            && db.Cycles.Any(c => c.Id == a.CycleId && c.Status == CycleStatus.Active))
                .OrderBy(a => a.Id)
                .Select(a => new MyAssignmentItem(
                    a.Id,
                    db.Cycles.Where(c => c.Id == a.CycleId).Select(c => c.Name).First(),
                    db.Employees.Where(e => e.Id == a.RevieweeId).Select(e => e.FullName).First(),
                    a.Relation,
                    a.SubmittedAt != null))
                .ToListAsync(ct);

        public async Task<Questionnaire> GetQuestionnaireAsync(
            int employeeId, int assignmentId, CancellationToken ct = default)
        {
            var assignment = await db.Assignments
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == assignmentId, ct)
                ?? throw new NotFoundException($"Assignment {assignmentId} was not found.");

            if (assignment.ReviewerId != employeeId)
                throw new ForbiddenException("You do not have access to this assignment.");

            var cycle = await db.Cycles
                .AsNoTracking()
                .Where(c => c.Id == assignment.CycleId)
                .Select(c => new { c.Status, c.TemplateId })
                .FirstAsync(ct);

            if (cycle.Status != CycleStatus.Active)
                throw new ConflictException("The cycle is not Active, so the questionnaire is not available.");

            var revieweeName = await db.Employees
                .AsNoTracking()
                .Where(e => e.Id == assignment.RevieweeId)
                .Select(e => e.FullName)
                .FirstAsync(ct);

            var questions = await db.Questions
                .AsNoTracking()
                .Where(q => q.TemplateId == cycle.TemplateId)
                .OrderBy(q => q.Order)
                .Select(q => new QuestionnaireQuestion(
                    q.Id,
                    q.Order,
                    q.Type,
                    db.Competencies.Where(c => c.Id == q.CompetencyId).Select(c => c.Name).FirstOrDefault(),
                    q.Text))
                .ToListAsync(ct);

            return new Questionnaire(
                assignment.Id, revieweeName, assignment.Relation, assignment.SubmittedAt != null, questions);
        }
    }
}
