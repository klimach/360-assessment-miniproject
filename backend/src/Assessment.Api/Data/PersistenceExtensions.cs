using Assessment.Api.Data.Seed;
using Assessment.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Assessment.Api.Data
{
    public static class PersistenceExtensions
    {
        public static IServiceCollection AddPersistence(this IServiceCollection services)
        {
            services.AddOptions<DatabaseOptions>()
                .BindConfiguration(DatabaseOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddDbContext<AppDbContext>((sp, options) => options.UseNpgsql(GetConnectionString(sp)));
            services.AddHealthChecks().AddNpgSql(GetConnectionString);

            services.AddOptions<SeedOptions>().BindConfiguration(SeedOptions.SectionName);
            services.TryAddScoped<IPasswordHasher<Employee>, PasswordHasher<Employee>>();
            services.AddScoped<DemoDataSeeder>();

            return services;
        }

        public static async Task InitializeDatabaseAsync(this WebApplication app)
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync(app.Lifetime.ApplicationStopping);
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(app.Lifetime.ApplicationStopping);
        }

        private static string GetConnectionString(IServiceProvider sp) =>
            sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default;
    }
}
