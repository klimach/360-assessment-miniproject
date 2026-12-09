using Assessment.Domain.Entities;
using Assessment.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Assessment.Infrastructure.Persistence.Seed
{
    public class DemoDataSeeder(AppDbContext db, IPasswordHasher<Employee> passwordHasher, IOptions<SeedOptions> options)
    {
        public const string CommunicationCompetency = "Комунікація";
        public const string ResponsibilityCompetency = "Відповідальність";
        public const string BasicTemplate = "Базова анкета";

        public async Task SeedAsync(CancellationToken ct = default)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            await SeedEmployeesAsync(ct);
            var competencies = await SeedCompetenciesAsync(ct);
            await SeedTemplateAsync(competencies, ct);

            await transaction.CommitAsync(ct);
        }

        private async Task SeedEmployeesAsync(CancellationToken ct)
        {
            if (await db.Employees.AnyAsync(ct))
            {
                return;
            }

            var adminPassword = Require(options.Value.AdminPassword, nameof(SeedOptions.AdminPassword));
            var employeePassword = Require(options.Value.EmployeePassword, nameof(SeedOptions.EmployeePassword));

            var svitlana = CreateEmployee("Світлана", "svitlana@demo.local", adminPassword, isAdmin: true);
            var olena = CreateEmployee("Олена", "olena@demo.local", employeePassword);
            db.Employees.AddRange(svitlana, olena);
            await db.SaveChangesAsync(ct);

            db.Employees.AddRange(
                CreateEmployee("Андрій", "andrii@demo.local", employeePassword, managerId: olena.Id),
                CreateEmployee("Марія", "maria@demo.local", employeePassword, managerId: olena.Id),
                CreateEmployee("Іван", "ivan@demo.local", employeePassword, managerId: olena.Id));
            await db.SaveChangesAsync(ct);
        }

        private async Task<Dictionary<string, Competency>> SeedCompetenciesAsync(CancellationToken ct)
        {
            string[] names = [CommunicationCompetency, ResponsibilityCompetency];

            var existing = await db.Competencies
                .Where(c => names.Contains(c.Name))
                .ToDictionaryAsync(c => c.Name, ct);

            foreach (var name in names.Where(n => !existing.ContainsKey(n)))
            {
                var competency = new Competency { Name = name };
                db.Competencies.Add(competency);
                existing[name] = competency;
            }

            await db.SaveChangesAsync(ct);
            return existing;
        }

        private async Task SeedTemplateAsync(Dictionary<string, Competency> competencies, CancellationToken ct)
        {
            if (await db.Templates.AnyAsync(t => t.Name == BasicTemplate, ct))
            {
                return;
            }

            var template = new Template { Name = BasicTemplate };
            db.Templates.Add(template);
            await db.SaveChangesAsync(ct);

            db.Questions.AddRange(
                new Question
                {
                    TemplateId = template.Id,
                    Order = 1,
                    Type = QuestionType.Rating,
                    CompetencyId = competencies[CommunicationCompetency].Id,
                    Text = "Наскільки чітко людина пояснює свої думки?"
                },
                new Question
                {
                    TemplateId = template.Id,
                    Order = 2,
                    Type = QuestionType.Rating,
                    CompetencyId = competencies[ResponsibilityCompetency].Id,
                    Text = "Наскільки людина дотримується домовленостей і термінів?"
                },
                new Question
                {
                    TemplateId = template.Id,
                    Order = 3,
                    Type = QuestionType.Text,
                    Text = "Що людині варто покращити?"
                });
            await db.SaveChangesAsync(ct);
        }

        private Employee CreateEmployee(string fullName, string email, string password, bool isAdmin = false, int? managerId = null)
        {
            var employee = new Employee
            {
                FullName = fullName,
                Email = email,
                IsAdmin = isAdmin,
                ManagerId = managerId
            };
            employee.PasswordHash = passwordHasher.HashPassword(employee, password);
            return employee;
        }

        private static string Require(string? value, string key) =>
            string.IsNullOrWhiteSpace(value)
                ? throw new InvalidOperationException($"{SeedOptions.SectionName}:{key} is not configured.")
                : value;
    }
}
