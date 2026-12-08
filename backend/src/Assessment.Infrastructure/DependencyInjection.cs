using Assessment.Application.Assignments;
using Assessment.Application.Auth;
using Assessment.Application.Common.Persistence;
using Assessment.Application.Competencies;
using Assessment.Application.Cycles;
using Assessment.Application.Employees;
using Assessment.Application.Templates;
using Assessment.Domain.Entities;
using Assessment.Infrastructure.Auth;
using Assessment.Infrastructure.Persistence;
using Assessment.Infrastructure.Persistence.Seed;
using Assessment.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Assessment.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services)
        {
            services.AddOptions<DatabaseOptions>()
                .BindConfiguration(DatabaseOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddDbContext<AppDbContext>((sp, options) => options.UseNpgsql(GetConnectionString(sp)));
            services.AddHealthChecks().AddNpgSql(GetConnectionString);

            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IEmployeeRepository, EmployeeRepository>();
            services.AddScoped<ICompetencyRepository, CompetencyRepository>();
            services.AddScoped<ITemplateRepository, TemplateRepository>();
            services.AddScoped<ICycleRepository, CycleRepository>();
            services.AddScoped<IAssignmentRepository, AssignmentRepository>();

            services.AddOptions<JwtOptions>()
                .BindConfiguration(JwtOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.TryAddSingleton(TimeProvider.System);
            services.TryAddScoped<IPasswordHasher<Employee>, PasswordHasher<Employee>>();
            services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();

            services.AddOptions<SeedOptions>().BindConfiguration(SeedOptions.SectionName);
            services.AddScoped<DemoDataSeeder>();

            return services;
        }

        public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
        {
            await using var scope = services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync(ct);
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(ct);
        }

        private static string GetConnectionString(IServiceProvider sp) =>
            sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default;
    }
}
