namespace ElectricityData.Application.Abstractions;

public interface IUnitOfWork
{
    IElectricityAggregateRepository ElectricityAggregates { get; }

    IImportRunRepository ImportRuns { get; }

    Task<bool> CanConnectAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken);
}
