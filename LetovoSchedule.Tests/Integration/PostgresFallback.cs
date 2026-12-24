using Npgsql;
using Testcontainers.PostgreSql;

namespace LetovoSchedule.Tests.Integration;

/// <summary>
/// Запускает тестовый контейнер PostgreSQL через Testcontainers. Если Docker
/// недоступен (например, в песочнице не работают bridge-сети), автоматически
/// переключается на локальный PostgreSQL с теми же учётными данными и отдельной
/// базой для каждого набора тестов. Параметры локального сервера можно
/// переопределить переменными LETOVO_LOCAL_POSTGRES_HOST/PORT/USER/PASSWORD.
/// </summary>
internal static class PostgresFallback
{
    public static async Task<(string ConnectionString, bool ContainerStarted)> StartAsync(
        PostgreSqlContainer container, string database)
    {
        try
        {
            await container.StartAsync();
            return (container.GetConnectionString(), true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            try
            {
                await container.DisposeAsync();
            }
            catch
            {
                // Контейнер мог не успеть создаться — игнорируем ошибку очистки.
            }

            var connectionString = LocalConnectionString(database);
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync();
                return (connectionString, false);
            }
            catch (Exception localEx)
            {
                throw new InvalidOperationException(
                    $"Не удалось запустить Testcontainers ({ex.GetType().Name}: {ex.Message}) " +
                    $"и подключиться к локальному PostgreSQL ({localEx.Message}). " +
                    "Запустите Docker или PostgreSQL с базами letovoschedule_tests/letovoschedule_webtests " +
                    "или задайте LETOVO_TEST_POSTGRES и LETOVO_TEST_POSTGRES_WEB.", ex);
            }
        }
    }

    private static string LocalConnectionString(string database)
    {
        var host = Environment.GetEnvironmentVariable("LETOVO_LOCAL_POSTGRES_HOST") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("LETOVO_LOCAL_POSTGRES_PORT") ?? "5432";
        var user = Environment.GetEnvironmentVariable("LETOVO_LOCAL_POSTGRES_USER") ?? "letovoschedule";
        var password = Environment.GetEnvironmentVariable("LETOVO_LOCAL_POSTGRES_PASSWORD") ?? "letovoschedule";
        return $"Host={host};Port={port};Database={database};Username={user};Password={password}";
    }
}
