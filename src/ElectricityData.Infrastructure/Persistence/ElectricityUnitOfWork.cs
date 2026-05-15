using ElectricityData.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace ElectricityData.Infrastructure.Persistence;

public sealed class ElectricityUnitOfWork(
    ElectricityDbContext dbContext,
    IElectricityAggregateRepository electricityAggregates,
    IImportRunRepository importRuns) : IUnitOfWork
{
    public IElectricityAggregateRepository ElectricityAggregates { get; } = electricityAggregates;

    public IImportRunRepository ImportRuns { get; } = importRuns;

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.CanConnectAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }
}
