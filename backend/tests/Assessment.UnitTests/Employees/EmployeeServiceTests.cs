using Assessment.Infrastructure.Repositories;
using Assessment.Application.Common.Exceptions;
using Assessment.Infrastructure.Persistence;
using Assessment.Application.Employees;
using Assessment.Application.Employees.Contracts;
using Assessment.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Assessment.UnitTests.Employees
{
    public class EmployeeServiceTests
    {
        private readonly AppDbContext db;
        private readonly EmployeeService svc;

        public EmployeeServiceTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            db = new AppDbContext(options);
            svc = new EmployeeService(
                new EmployeeRepository(db), new UnitOfWork(db), new PasswordHasher<Employee>(),
                new EmployeeManagerValidator(new EmployeeRepository(db)));
        }

        [Fact]
        public async Task Create_NormalizesEmail_AndNeverCreatesAdmin()
        {
            var result = await svc.CreateAsync(
                new CreateEmployeeRequest("New", "  New@Test.COM ", "password1"));

            Assert.Equal("new@test.com", result.Email);
            Assert.False(result.IsAdmin);
        }

        [Fact]
        public async Task Create_SavesHashThatMatchesPassword()
        {
            var result = await svc.CreateAsync(
                new CreateEmployeeRequest("New", "new@test.com", "password1"));

            var saved = await db.Employees.AsNoTracking().SingleAsync(e => e.Id == result.Id);
            var verification = new PasswordHasher<Employee>()
                .VerifyHashedPassword(saved, saved.PasswordHash, "password1");

            Assert.Equal(PasswordVerificationResult.Success, verification);
        }

        [Fact]
        public async Task Create_ReturnsManagerName()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            var result = await svc.CreateAsync(
                new CreateEmployeeRequest("Andriy", "andriy@test.com", "password1", 1));

            Assert.Equal(1, result.ManagerId);
            Assert.Equal("Olena", result.ManagerName);
        }

        [Fact]
        public async Task Create_Throws_WhenPasswordTooShort()
        {
            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateEmployeeRequest("New", "new@test.com", "short")));

            Assert.True(ex.Errors.ContainsKey("Password"));
        }

        [Fact]
        public async Task Create_Throws_WhenManagerIsAdmin()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Svitlana", Email = "svitlana@test.com", PasswordHash = "hash", IsAdmin = true });
            await db.SaveChangesAsync();

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateEmployeeRequest("New", "new@test.com", "password1", 1)));

            Assert.True(ex.Errors.ContainsKey("ManagerId"));
        }

        [Fact]
        public async Task Create_Throws_WhenManagerDoesNotExist()
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => svc.CreateAsync(new CreateEmployeeRequest("New", "new@test.com", "password1", 9999)));
        }

        [Fact]
        public async Task Create_Throws_WhenEmailExistsInDifferentCase()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(
                () => svc.CreateAsync(new CreateEmployeeRequest("Other", "OLENA@Test.com", "password1")));
        }

        [Fact]
        public async Task Update_Throws_WhenManagerIsSelf()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.UpdateAsync(1, new UpdateEmployeeRequest("Olena", "olena@test.com", null, 1)));

            Assert.True(ex.Errors.ContainsKey("ManagerId"));
        }

        [Fact]
        public async Task Update_Throws_WhenNewManagerIsDirectSubordinate()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" },
                new Employee { Id = 2, FullName = "Andriy", Email = "andriy@test.com", PasswordHash = "hash", ManagerId = 1 });
            await db.SaveChangesAsync();

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.UpdateAsync(1, new UpdateEmployeeRequest("Olena", "olena@test.com", null, 2)));

            Assert.True(ex.Errors.ContainsKey("ManagerId"));
        }

        [Fact]
        public async Task Update_Throws_WhenNewManagerIsIndirectSubordinate()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "A", Email = "a@test.com", PasswordHash = "hash" },
                new Employee { Id = 2, FullName = "B", Email = "b@test.com", PasswordHash = "hash", ManagerId = 1 },
                new Employee { Id = 3, FullName = "C", Email = "c@test.com", PasswordHash = "hash", ManagerId = 2 });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ValidationException>(
                () => svc.UpdateAsync(1, new UpdateEmployeeRequest("A", "a@test.com", null, 3)));
        }

        [Fact]
        public async Task Update_Throws_WhenCycleGoesThroughSeveralLevels()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "A", Email = "a@test.com", PasswordHash = "hash" },
                new Employee { Id = 2, FullName = "B", Email = "b@test.com", PasswordHash = "hash", ManagerId = 1 },
                new Employee { Id = 3, FullName = "C", Email = "c@test.com", PasswordHash = "hash", ManagerId = 2 },
                new Employee { Id = 4, FullName = "D", Email = "d@test.com", PasswordHash = "hash", ManagerId = 3 });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ValidationException>(
                () => svc.UpdateAsync(1, new UpdateEmployeeRequest("A", "a@test.com", null, 4)));
        }

        [Fact]
        public async Task Update_Throws_WhenManagerIsAdmin()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Svitlana", Email = "svitlana@test.com", PasswordHash = "hash", IsAdmin = true },
                new Employee { Id = 2, FullName = "Andriy", Email = "andriy@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ValidationException>(
                () => svc.UpdateAsync(2, new UpdateEmployeeRequest("Andriy", "andriy@test.com", null, 1)));
        }

        [Fact]
        public async Task Update_Throws_WhenAdminGetsManager()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Svitlana", Email = "svitlana@test.com", PasswordHash = "hash", IsAdmin = true },
                new Employee { Id = 2, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ValidationException>(
                () => svc.UpdateAsync(1, new UpdateEmployeeRequest("Svitlana", "svitlana@test.com", null, 2)));
        }

        [Fact]
        public async Task Update_ChangesManager_WhenNoCycle()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" },
                new Employee { Id = 2, FullName = "Andriy", Email = "andriy@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            var result = await svc.UpdateAsync(2, new UpdateEmployeeRequest("Andriy", "andriy@test.com", null, 1));

            Assert.Equal(1, result.ManagerId);
            Assert.Equal("Olena", result.ManagerName);
        }

        [Fact]
        public async Task Update_AllowsManagerInDifferentBranch()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" },
                new Employee { Id = 2, FullName = "Andriy", Email = "andriy@test.com", PasswordHash = "hash", ManagerId = 1 },
                new Employee { Id = 3, FullName = "Ivan", Email = "ivan@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            var result = await svc.UpdateAsync(2, new UpdateEmployeeRequest("Andriy", "andriy@test.com", null, 3));

            Assert.Equal(3, result.ManagerId);
        }

        [Fact]
        public async Task Update_Throws_WhenEmailBelongsToAnotherEmployee()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" },
                new Employee { Id = 2, FullName = "Andriy", Email = "andriy@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            await Assert.ThrowsAsync<ConflictException>(
                () => svc.UpdateAsync(2, new UpdateEmployeeRequest("Andriy", "OLENA@test.com", null, null)));
        }

        [Fact]
        public async Task Update_AllowsKeepingOwnEmail()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            var result = await svc.UpdateAsync(1, new UpdateEmployeeRequest("Olena", "olena@test.com", null, null));

            Assert.Equal("olena@test.com", result.Email);
        }

        [Fact]
        public async Task Update_Throws_WhenEmployeeNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(
                () => svc.UpdateAsync(9999, new UpdateEmployeeRequest("X", "x@test.com", null, null)));
        }

        [Fact]
        public async Task Update_WithoutPassword_KeepsPasswordHash()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            await svc.UpdateAsync(1, new UpdateEmployeeRequest("Olena", "olena@test.com", null, null));

            var saved = await db.Employees.AsNoTracking().SingleAsync(e => e.Id == 1);
            Assert.Equal("hash", saved.PasswordHash);
        }

        [Fact]
        public async Task Update_WithEmptyPassword_KeepsPasswordHash()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            await svc.UpdateAsync(1, new UpdateEmployeeRequest("Olena", "olena@test.com", "", null));

            var saved = await db.Employees.AsNoTracking().SingleAsync(e => e.Id == 1);
            Assert.Equal("hash", saved.PasswordHash);
        }

        [Fact]
        public async Task Update_WithPassword_ChangesPasswordHash()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            await svc.UpdateAsync(1, new UpdateEmployeeRequest("Olena", "olena@test.com", "newpassword1", null));

            var saved = await db.Employees.AsNoTracking().SingleAsync(e => e.Id == 1);
            Assert.NotEqual("hash", saved.PasswordHash);
        }

        [Fact]
        public async Task Update_Throws_WhenNewPasswordTooShort()
        {
            db.Employees.Add(new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => svc.UpdateAsync(1, new UpdateEmployeeRequest("Olena", "olena@test.com", "short", null)));

            Assert.True(ex.Errors.ContainsKey("Password"));
        }

        [Fact]
        public async Task Update_DoesNotChangeIsAdmin()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Svitlana", Email = "svitlana@test.com", PasswordHash = "hash", IsAdmin = true },
                new Employee { Id = 2, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" });
            await db.SaveChangesAsync();

            await svc.UpdateAsync(1, new UpdateEmployeeRequest("Svitlana", "svitlana@test.com", null, null));
            await svc.UpdateAsync(2, new UpdateEmployeeRequest("Olena", "olena@test.com", null, null));

            Assert.True((await db.Employees.AsNoTracking().SingleAsync(e => e.Id == 1)).IsAdmin);
            Assert.False((await db.Employees.AsNoTracking().SingleAsync(e => e.Id == 2)).IsAdmin);
        }

        [Fact]
        public async Task Get_Throws_WhenEmployeeNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => svc.GetAsync(9999));
        }

        [Fact]
        public async Task GetAll_ReturnsManagerNames()
        {
            db.Employees.AddRange(
                new Employee { Id = 1, FullName = "Olena", Email = "olena@test.com", PasswordHash = "hash" },
                new Employee { Id = 2, FullName = "Andriy", Email = "andriy@test.com", PasswordHash = "hash", ManagerId = 1 });
            await db.SaveChangesAsync();

            var all = await svc.GetAllAsync();

            Assert.Equal(2, all.Count);
            Assert.Null(all.Single(e => e.FullName == "Olena").ManagerName);
            Assert.Equal("Olena", all.Single(e => e.FullName == "Andriy").ManagerName);
        }
    }
}

