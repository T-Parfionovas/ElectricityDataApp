using ElectricityData.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ElectricityData.Tests;

public sealed class ElectricityDbMigrationTests
{
    [Fact]
    public async Task MigrateAsync_creates_schema_for_empty_database()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        await using var dbContext = CreateDbContext(connection);

        // Act
        await dbContext.Database.MigrateAsync(cancellationToken);

        // Assert
        Assert.True(await TableExistsAsync(connection, "electricity_aggregates", cancellationToken));
        Assert.True(await TableExistsAsync(connection, "import_runs", cancellationToken));
        Assert.True(await TableExistsAsync(connection, "__EFMigrationsHistory", cancellationToken));
    }

    [Fact]
    public async Task MigrateAsync_can_baseline_database_created_with_ensure_created()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);

        await using (var dbContext = CreateDbContext(connection))
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        await using (var dbContext = CreateDbContext(connection))
        {
            // Act
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        // Assert
        Assert.True(await TableExistsAsync(connection, "electricity_aggregates", cancellationToken));
        Assert.True(await TableExistsAsync(connection, "import_runs", cancellationToken));
        Assert.True(await TableExistsAsync(connection, "__EFMigrationsHistory", cancellationToken));
    }

    private static ElectricityDbContext CreateDbContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ElectricityDbContext>()
            .UseSqlite(connection)
            .Options;

        return new ElectricityDbContext(options);
    }

    private static async Task<bool> TableExistsAsync(
        SqliteConnection connection,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM sqlite_master
            WHERE type = 'table' AND name = $tableName;
            """;
        command.Parameters.AddWithValue("$tableName", tableName);

        var result = (long)(await command.ExecuteScalarAsync(cancellationToken) ?? 0L);
        return result > 0;
    }
}
