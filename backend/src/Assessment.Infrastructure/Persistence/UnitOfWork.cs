using Assessment.Application.Common.Exceptions;
using Assessment.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Assessment.Infrastructure.Persistence
{
    public class UnitOfWork(AppDbContext db) : IUnitOfWork
    {
        public async Task SaveChangesAsync(CancellationToken ct = default)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new UniqueConstraintViolationException(ex);
            }
        }
    }
}
