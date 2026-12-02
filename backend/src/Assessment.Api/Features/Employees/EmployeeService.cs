using Assessment.Api.Common.Errors;
using Assessment.Api.Data;
using Assessment.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Assessment.Api.Features.Employees
{

    public class EmployeeService(AppDbContext db, IPasswordHasher<Employee> hasher, EmployeeManagerValidator managerValidator)
    {
        private const int MinPasswordLength = 8;

        public async Task<List<EmployeeResponse>> GetAllAsync(CancellationToken ct = default) =>
            await Query(db.Employees.AsNoTracking().OrderBy(e => e.FullName))
                .ToListAsync(ct);

        public async Task<EmployeeResponse> GetAsync(int id, CancellationToken ct = default) =>
            await Query(db.Employees.AsNoTracking().Where(e => e.Id == id))
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException($"Employee {id} was not found.");

        public async Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request, CancellationToken ct = default)
        {
            ValidatePassword(request.Password);
            var email = NormalizeEmail(request.Email);

            await ValidateEmailFreeAsync(email, exceptId: null, ct);
            await managerValidator.ValidateManagerAsync(null, request.ManagerId, ct);

            var employee = new Employee
            {
                FullName = request.FullName.Trim(),
                Email = email,
                ManagerId = request.ManagerId,
                IsAdmin = false
            };
            employee.PasswordHash = hasher.HashPassword(employee, request.Password);

            db.Employees.Add(employee);
            await SaveAsync(ct);

            return await GetAsync(employee.Id, ct);
        }

        public async Task<EmployeeResponse> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken ct = default)
        {
            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
                ?? throw new NotFoundException($"Employee {id} was not found.");

            var email = NormalizeEmail(request.Email);
            await ValidateEmailFreeAsync(email, exceptId: id, ct);

            if (employee.IsAdmin && request.ManagerId is not null)
                throw new ValidationException("ManagerId", "Admin cannot have a manager.");

            await managerValidator.ValidateManagerAsync(id, request.ManagerId, ct);

            if (!string.IsNullOrEmpty(request.Password))
            {
                ValidatePassword(request.Password);
                employee.PasswordHash = hasher.HashPassword(employee, request.Password);
            }

            employee.FullName = request.FullName.Trim();
            employee.Email = email;
            employee.ManagerId = request.ManagerId;

            await SaveAsync(ct);

            return await GetAsync(id, ct);
        }

        private async Task ValidateEmailFreeAsync(string email, int? exceptId, CancellationToken ct)
        {
            var taken = await db.Employees.AnyAsync(e => e.Email == email && e.Id != exceptId, ct);
            if (taken) throw new ConflictException("Email is already in use.");
        }

        private static void ValidatePassword(string password)
        {
            if (password.Length < MinPasswordLength)
                throw new ValidationException("Password", $"Password must be at least {MinPasswordLength} characters.");
        }

        private async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new ConflictException("Email is already in use.");
            }
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        private IQueryable<EmployeeResponse> Query(IQueryable<Employee> employees) =>
            employees.Select(e => new EmployeeResponse(
                e.Id, e.FullName, e.Email, e.ManagerId,
                db.Employees.Where(m => m.Id == e.ManagerId).Select(m => m.FullName).FirstOrDefault(),
                e.IsAdmin));
    }
}