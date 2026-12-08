using Assessment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Assessment.IntegrationTests
{
    public sealed class PostgresFixture : IAsyncLifetime
    {
        private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16").Build();

        public Task InitializeAsync() => _container.StartAsync();

        public Task DisposeAsync() => _container.DisposeAsync().AsTask();

        public string CreateDatabaseConnectionString() =>
            new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
            {
                Database = $"test_{Guid.NewGuid():N}"
            }.ConnectionString;

        public async Task<DbContextOptions<AppDbContext>> CreateMigratedDatabaseAsync()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(CreateDatabaseConnectionString()).Options;
            await using var db = new AppDbContext(options);
            await db.Database.MigrateAsync();
            return options;
        }
    }

    [CollectionDefinition(Name)]
    public class PostgresCollection : ICollectionFixture<PostgresFixture>
    {
        public const string Name = "Postgres";
    }
}
