using Assessment.Api.Common.Errors;
using Assessment.Api.Data;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Assessment.Api.Features.Cycles
{
    public class CycleService(AppDbContext db, IAssignmentMatrixGenerator matrixGenerator)
    {
        public const int MaxNameLength = 200;

        public async Task<List<CycleListItem>> GetAllAsync(CancellationToken ct = default) =>
            await db.Cycles
                .AsNoTracking()
                .OrderByDescending(c => c.Id)
                .Select(c => new CycleListItem(
                    c.Id,
                    c.Name,
                    db.Templates.Where(t => t.Id == c.TemplateId).Select(t => t.Name).First(),
                    c.Status))
                .ToListAsync(ct);

        public async Task<CycleDetails> GetAsync(int id, CancellationToken ct = default) =>
            await db.Cycles
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new CycleDetails(
                    c.Id,
                    c.Name,
                    c.TemplateId,
                    db.Templates.Where(t => t.Id == c.TemplateId).Select(t => t.Name).First(),
                    c.Status))
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException($"Cycle {id} was not found.");

        public async Task<CycleAssignmentsResponse> GetAssignmentsAsync(int id, CancellationToken ct = default)
        {
            var status = await db.Cycles
                .Where(c => c.Id == id)
                .Select(c => (CycleStatus?)c.Status)
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException($"Cycle {id} was not found.");

            if (status == CycleStatus.Draft)
                return new CycleAssignmentsResponse(id, status, 0, []);

            var assignments = await db.Assignments
                .AsNoTracking()
                .Where(a => a.CycleId == id)
                .OrderBy(a => a.Id)
                .Select(a => new CycleAssignmentItem(
                    a.Id,
                    db.Employees.Where(e => e.Id == a.ReviewerId).Select(e => e.FullName).First(),
                    db.Employees.Where(e => e.Id == a.RevieweeId).Select(e => e.FullName).First(),
                    a.Relation,
                    a.SubmittedAt != null))
                .ToListAsync(ct);

            return new CycleAssignmentsResponse(id, status, CalculateProgress(assignments), assignments);
        }

        public async Task<CycleDetails> CreateAsync(CreateCycleRequest request, CancellationToken ct = default)
        {
            var name = request.Name?.Trim() ?? string.Empty;

            if (name.Length == 0)
                throw new ValidationException("Name", "Name is required.");
            if (name.Length > MaxNameLength)
                throw new ValidationException("Name", $"Name must not exceed {MaxNameLength} characters.");

            if (request.TemplateId is null)
                throw new ValidationException("TemplateId", "TemplateId is required.");

            var templateId = request.TemplateId.Value;

            if (!await db.Templates.AnyAsync(t => t.Id == templateId, ct))
                throw new ValidationException("TemplateId", "Template was not found.");

            if (!await HasRatingQuestionAsync(templateId, ct))
                throw new ValidationException("TemplateId", "The template must contain at least one Rating question.");

            var cycle = new Cycle { Name = name, TemplateId = templateId, Status = CycleStatus.Draft };
            db.Cycles.Add(cycle);
            await db.SaveChangesAsync(ct);

            return await GetAsync(cycle.Id, ct);
        }

        public async Task<CycleDetails> StartAsync(int id, CancellationToken ct = default)
        {
            var cycle = await db.Cycles.FirstOrDefaultAsync(c => c.Id == id, ct)
                ?? throw new NotFoundException($"Cycle {id} was not found.");

            if (cycle.Status != CycleStatus.Draft)
                throw new ConflictException(
                    $"A cycle in status {cycle.Status} cannot be started. Only a Draft cycle can be started.");

            if (!await HasRatingQuestionAsync(cycle.TemplateId, ct))
                throw new ConflictException("The template no longer contains a Rating question.");

            if (await db.Cycles.AnyAsync(c => c.Status == CycleStatus.Active && c.Id != id, ct))
                throw new ConflictException("Another cycle is already Active. Only one cycle can be Active at a time.");

            var employees = await db.Employees.AsNoTracking().ToListAsync(ct);

            if (!employees.Any(e => !e.IsAdmin))
                throw new ConflictException("There are no employees to assess (all employees are Admins).");

            db.Assignments.AddRange(matrixGenerator.Generate(cycle.Id, employees));
            cycle.Status = CycleStatus.Active;

            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new ConflictException("Another cycle is already Active. Only one cycle can be Active at a time.");
            }

            return await GetAsync(id, ct);
        }

        public async Task<CycleDetails> CloseAsync(int id, CancellationToken ct = default)
        {
            var cycle = await db.Cycles.FirstOrDefaultAsync(c => c.Id == id, ct)
                ?? throw new NotFoundException($"Cycle {id} was not found.");

            if (cycle.Status != CycleStatus.Active)
                throw new ConflictException(
                    $"A cycle in status {cycle.Status} cannot be closed. Only an Active cycle can be closed.");

            cycle.Status = CycleStatus.Closed;
            await db.SaveChangesAsync(ct);

            return await GetAsync(id, ct);
        }

        private static int CalculateProgress(List<CycleAssignmentItem> assignments) =>
            assignments.Count == 0
                ? 0
                : (int)Math.Round(100.0 * assignments.Count(a => a.IsSubmitted) / assignments.Count, MidpointRounding.AwayFromZero);

        private Task<bool> HasRatingQuestionAsync(int templateId, CancellationToken ct) =>
            db.Questions.AnyAsync(q => q.TemplateId == templateId && q.Type == QuestionType.Rating, ct);
    }
}
