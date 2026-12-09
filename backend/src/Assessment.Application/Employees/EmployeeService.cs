using Assessment.Application.Common.Exceptions;
using Assessment.Application.Common.Persistence;
using Assessment.Application.Employees.Contracts;
using Assessment.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Assessment.Application.Employees
{
    public class EmployeeService(
        IEmployeeRepository employees,
        IUnitOfWork unitOfWork,
        IPasswordHasher<Employee> hasher,
        EmployeeManagerValidator managerValidator)
    {
        private const int MinPasswordLength = 8;

        public Task<List<EmployeeResponse>> GetAllAsync(CancellationToken ct = default) =>
            employees.ListAsync(ct);

        public async Task<EmployeeResponse> GetAsync(int id, CancellationToken ct = default) =>
            await employees.GetResponseAsync(id, ct)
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

            employees.Add(employee);
            await SaveAsync(ct);

            return await GetAsync(employee.Id, ct);
        }

        public async Task<EmployeeResponse> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken ct = default)
        {
            var employee = await employees.GetByIdAsync(id, ct)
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
            if (await employees.EmailExistsAsync(email, exceptId, ct))
                throw new ConflictException("Email is already in use.");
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
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (UniqueConstraintViolationException)
            {
                throw new ConflictException("Email is already in use.");
            }
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
    }
}
