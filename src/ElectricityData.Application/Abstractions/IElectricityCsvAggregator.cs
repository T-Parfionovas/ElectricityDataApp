using ElectricityData.Application.Models;

namespace ElectricityData.Application.Abstractions;

public interface IElectricityCsvAggregator
{
    Task<IReadOnlyList<ElectricityAggregateResult>> AggregateAsync(
        Stream csv,
        MonthlyResource resource,
        CancellationToken cancellationToken);
}
