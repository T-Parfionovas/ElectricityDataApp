using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Storage;

namespace ElectricityData.Infrastructure.Persistence;

public sealed class SqliteTransientExecutionStrategy(ExecutionStrategyDependencies dependencies)
    : ExecutionStrategy(dependencies, DefaultMaxRetryCount, SqliteMaxRetryDelay)
{
    private const int SqliteBusy = 5;
    private const int SqliteLocked = 6;
    private const int SqliteIoErr = 10;

    private static readonly TimeSpan SqliteMaxRetryDelay = TimeSpan.FromSeconds(5);

    protected override bool ShouldRetryOn(Exception exception)
    {
        return exception switch
        {
            SqliteException sqliteException => sqliteException.SqliteErrorCode is SqliteBusy or SqliteLocked or SqliteIoErr,
            IOException => true,
            TimeoutException => true,
            _ => false
        };
    }
}
