using Assessment.Application.Employees;
using Assessment.Application.Employees.Contracts;
using Assessment.Domain.Entities;
using Assessment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Assessment.Infrastructure.Repositories
{
    public class EmployeeRepository(AppDbContext db) : IEmployeeRepository
    {
        public Task<List<EmployeeResponse>> ListAsync(CancellationToken ct = default) =>
            ToResponse(db.Employees.AsNoTracking().OrderBy(e => e.FullName)).ToListAsync(ct);

        public Task<EmployeeResponse?> GetResponseAsync(int id, CancellationToken ct = default) =>
            ToResponse(db.Employees.AsNoTracking().Where(e => e.Id == id)).FirstOrDefaultAsync(ct);

        public Task<List<Employee>> GetAllAsync(CancellationToken ct = default) =>
            db.Employees.AsNoTracking().ToListAsync(ct);

        public Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);

        public Task<Employee?> GetByEmailAsync(string email, CancellationToken ct = default) =>
            db.Employees.SingleOrDefaultAsync(e => e.Email.ToLower() == email, ct);

        public Task<string?> GetFullNameAsync(int id, CancellationToken ct = default) =>
            db.Employees.AsNoTracking().Where(e => e.Id == id).Select(e => e.FullName).FirstOrDefaultAsync(ct);

        public Task<bool?> IsAdminAsync(int id, CancellationToken ct = default) =>
            db.Employees.Where(e => e.Id == id).Select(e => (bool?)e.IsAdmin).FirstOrDefaultAsync(ct);

        public Task<bool> EmailExistsAsync(string email, int? exceptId, CancellationToken ct = default) =>
            db.Employees.AnyAsync(e => e.Email == email && e.Id != exceptId, ct);

        public Task<Dictionary<int, int?>> GetManagerMapAsync(CancellationToken ct = default) =>
            db.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.ManagerId, ct);

        public void Add(Employee employee) => db.Employees.Add(employee);

        private IQueryable<EmployeeResponse> ToResponse(IQueryable<Employee> employees) =>
            employees.Select(e => new EmployeeResponse(
                e.Id, e.FullName, e.Email, e.ManagerId,
                db.Employees.Where(m => m.Id == e.ManagerId).Select(m => m.FullName).FirstOrDefault(),
                e.IsAdmin));
    }
}
