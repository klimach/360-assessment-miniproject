using Assessment.Application.Assignments;
using Assessment.Application.Common.Exceptions;
using Assessment.Application.Common.Persistence;
using Assessment.Application.Cycles.Contracts;
using Assessment.Application.Employees;
using Assessment.Application.Templates;
using Assessment.Domain.Entities;
using Assessment.Domain.Enums;

namespace Assessment.Application.Cycles
{
    public class CycleService(
        ICycleRepository cycles,
        ITemplateRepository templates,
        IEmployeeRepository employees,
        IAssignmentRepository assignments,
        IUnitOfWork unitOfWork,
        IAssignmentMatrixGenerator matrixGenerator)
    {
        public const int MaxNameLength = 200;

        public Task<List<CycleListItem>> GetAllAsync(CancellationToken ct = default) =>
            cycles.ListAsync(ct);

        public async Task<CycleDetails> GetAsync(int id, CancellationToken ct = default) =>
            await cycles.GetDetailsAsync(id, ct)
                ?? throw new NotFoundException($"Cycle {id} was not found.");

        public async Task<CycleAssignmentsResponse> GetAssignmentsAsync(int id, CancellationToken ct = default)
        {
            var cycle = await cycles.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Cycle {id} was not found.");

            if (cycle.Status == CycleStatus.Draft)
                return new CycleAssignmentsResponse(id, cycle.Status, 0, []);

            var items = await assignments.ListForCycleAsync(id, ct);

            return new CycleAssignmentsResponse(id, cycle.Status, CalculateProgress(items), items);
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

            if (!await templates.ExistsAsync(templateId, ct))
                throw new ValidationException("TemplateId", "Template was not found.");

            if (!await templates.HasRatingQuestionAsync(templateId, ct))
                throw new ValidationException("TemplateId", "The template must contain at least one Rating question.");

            var cycle = new Cycle { Name = name, TemplateId = templateId, Status = CycleStatus.Draft };
            cycles.Add(cycle);
            await unitOfWork.SaveChangesAsync(ct);

            return await GetAsync(cycle.Id, ct);
        }

        public async Task<CycleDetails> StartAsync(int id, CancellationToken ct = default)
        {
            var cycle = await cycles.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Cycle {id} was not found.");

            if (cycle.Status != CycleStatus.Draft)
                throw new ConflictException(
                    $"A cycle in status {cycle.Status} cannot be started. Only a Draft cycle can be started.");

            if (!await templates.HasRatingQuestionAsync(cycle.TemplateId, ct))
                throw new ConflictException("The template no longer contains a Rating question.");

            if (await cycles.AnyActiveExceptAsync(id, ct))
                throw new ConflictException("Another cycle is already Active. Only one cycle can be Active at a time.");

            var participants = await employees.GetAllAsync(ct);

            if (!participants.Any(e => !e.IsAdmin))
                throw new ConflictException("There are no employees to assess (all employees are Admins).");

            assignments.AddRange(matrixGenerator.Generate(cycle.Id, participants));
            cycle.Status = CycleStatus.Active;

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (UniqueConstraintViolationException)
            {
                throw new ConflictException("Another cycle is already Active. Only one cycle can be Active at a time.");
            }

            return await GetAsync(id, ct);
        }

        public async Task<CycleDetails> CloseAsync(int id, CancellationToken ct = default)
        {
            var cycle = await cycles.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Cycle {id} was not found.");

            if (cycle.Status != CycleStatus.Active)
                throw new ConflictException(
                    $"A cycle in status {cycle.Status} cannot be closed. Only an Active cycle can be closed.");

            cycle.Status = CycleStatus.Closed;
            await unitOfWork.SaveChangesAsync(ct);

            return await GetAsync(id, ct);
        }

        private static int CalculateProgress(List<CycleAssignmentItem> assignments) =>
            assignments.Count == 0
                ? 0
                : (int)Math.Round(100.0 * assignments.Count(a => a.IsSubmitted) / assignments.Count, MidpointRounding.AwayFromZero);
    }
}
