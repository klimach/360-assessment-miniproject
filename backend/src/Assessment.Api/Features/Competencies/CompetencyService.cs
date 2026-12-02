using Assessment.Api.Common.Errors;
using Assessment.Api.Data;
using Assessment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Assessment.Api.Features.Competencies
{
    public class CompetencyService(AppDbContext db)
    {
        public const int MaxNameLength = 100;

        public async Task<List<CompetencyResponse>> GetAllAsync(CancellationToken ct = default) =>
            await db.Competencies
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CompetencyResponse(c.Id, c.Name))
                .ToListAsync(ct);

        public async Task<CompetencyResponse> CreateAsync(CreateCompetencyRequest request, CancellationToken ct = default)
        {
            var name = request.Name?.Trim() ?? string.Empty;

            if (name.Length == 0)
                throw new ValidationException("Name", "Name is required.");

            if (name.Length > MaxNameLength)
                throw new ValidationException("Name", $"Name must not exceed {MaxNameLength} characters.");

            var lower = name.ToLowerInvariant();
            var exists = await db.Competencies.AnyAsync(c => c.Name.ToLower() == lower, ct);
            if (exists)
                throw new ConflictException("Competency with this name already exists.");

            var competency = new Competency { Name = name };
            db.Competencies.Add(competency);

            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new ConflictException("Competency with this name already exists.");
            }

            return new CompetencyResponse(competency.Id, competency.Name);
        }
    }
}