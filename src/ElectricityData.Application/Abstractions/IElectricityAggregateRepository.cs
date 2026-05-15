using ElectricityData.Domain.Entities;

namespace ElectricityData.Application.Abstractions;

public interface IElectricityAggregateRepository
{
    Task<IReadOnlyList<ElectricityAggregateEntity>> GetAsync(
        string? yearMonth,
        string? region,
        CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    Task ReplaceMonthAsync(
        string yearMonth,
        IEnumerable<ElectricityAggregateEntity> aggregates,
        CancellationToken cancellationToken);
}
