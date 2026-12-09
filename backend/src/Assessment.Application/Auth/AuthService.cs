using Assessment.Application.Auth.Contracts;
using Assessment.Application.Common.Persistence;
using Assessment.Application.Employees;
using Assessment.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Assessment.Application.Auth
{
    public class AuthService(
        IEmployeeRepository employees,
        IUnitOfWork unitOfWork,
        IPasswordHasher<Employee> passwordHasher,
        ITokenGenerator tokenGenerator)
    {
        private static readonly Employee TimingDummy = new();
        private static readonly string TimingDummyHash = new PasswordHasher<Employee>().HashPassword(TimingDummy, Guid.NewGuid().ToString());

        public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var employee = await employees.GetByEmailAsync(email, ct);

            if (employee is null)
            {
                passwordHasher.VerifyHashedPassword(TimingDummy, TimingDummyHash, request.Password);
                return null;
            }

            var result = passwordHasher.VerifyHashedPassword(employee, employee.PasswordHash, request.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                employee.PasswordHash = passwordHasher.HashPassword(employee, request.Password);
                await unitOfWork.SaveChangesAsync(ct);
            }

            var token = tokenGenerator.Generate(employee);
            return new LoginResponse(token.Value, token.ExpiresAt, Roles.Of(employee), employee.FullName);
        }
    }
}
