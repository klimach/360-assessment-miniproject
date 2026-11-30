using Assessment.Api.Data;
using Assessment.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Assessment.Api.Features.Auth
{
    public class AuthService(AppDbContext db, IPasswordHasher<Employee> passwordHasher, JwtTokenGenerator tokenGenerator)
    {
        private static readonly Employee TimingDummy = new();
        private static readonly string TimingDummyHash = new PasswordHasher<Employee>().HashPassword(TimingDummy, Guid.NewGuid().ToString());

        public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var employee = await db.Employees.SingleOrDefaultAsync(e => e.Email.ToLower() == email, ct);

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
                await db.SaveChangesAsync(ct);
            }

            var token = tokenGenerator.Generate(employee);
            return new LoginResponse(token.Value, token.ExpiresAt, Roles.Of(employee), employee.FullName);
        }
    }
}
