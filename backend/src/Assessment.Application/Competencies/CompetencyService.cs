using Assessment.Application.Common.Exceptions;
using Assessment.Application.Common.Persistence;
using Assessment.Application.Competencies.Contracts;
using Assessment.Domain.Entities;

namespace Assessment.Application.Competencies
{
    public class CompetencyService(ICompetencyRepository competencies, IUnitOfWork unitOfWork)
    {
        public const int MaxNameLength = 100;

        public async Task<List<CompetencyResponse>> GetAllAsync(CancellationToken ct = default) =>
            (await competencies.GetAllAsync(ct))
                .Select(c => new CompetencyResponse(c.Id, c.Name))
                .ToList();

        public async Task<CompetencyResponse> CreateAsync(CreateCompetencyRequest request, CancellationToken ct = default)
        {
            var name = request.Name?.Trim() ?? string.Empty;

            if (name.Length == 0)
                throw new ValidationException("Name", "Name is required.");

            if (name.Length > MaxNameLength)
                throw new ValidationException("Name", $"Name must not exceed {MaxNameLength} characters.");

            if (await competencies.NameExistsAsync(name, ct))
                throw new ConflictException("Competency with this name already exists.");

            var competency = new Competency { Name = name };
            competencies.Add(competency);

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (UniqueConstraintViolationException)
            {
                throw new ConflictException("Competency with this name already exists.");
            }

            return new CompetencyResponse(competency.Id, competency.Name);
        }
    }
}
