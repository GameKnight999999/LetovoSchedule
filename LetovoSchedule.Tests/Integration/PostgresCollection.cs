using LetovoSchedule.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace LetovoSchedule.Tests.Integration;

/// <summary>
/// Один контейнер PostgreSQL на весь интеграционный прогон (Testcontainers).
/// Если в окружении задана переменная LETOVO_TEST_POSTGRES (готовая строка подключения
/// к пустой тестовой БД), контейнер не поднимается — тесты идут по этой строке.
/// Это позволяет запускать интеграционные тесты там, где Docker-сети недоступны.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? container;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable("LETOVO_TEST_POSTGRES");
        if (!string.IsNullOrWhiteSpace(external))
        {
            ConnectionString = external;
        }
        else
        {
            container = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .WithDatabase("letovoschedule_tests")
                .WithUsername("letovoschedule")
                .WithPassword("letovoschedule")
                .Build();
            await container.StartAsync();
            ConnectionString = container.GetConnectionString();
        }

        await using var db = new ApplicationDbContext(TestHelpers.DbOptions(ConnectionString));
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (container is not null)
        {
            await container.DisposeAsync();
        }
    }

    public IDbContextFactory<ApplicationDbContext> CreateFactory() =>
        new TestDbContextFactory(ConnectionString);

    private sealed class TestDbContextFactory(string connectionString) : IDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext()
        {
            return new ApplicationDbContext(TestHelpers.DbOptions(connectionString));
        }
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
