using ElectricityData.Application.Models;

namespace ElectricityData.Application.Abstractions;

public interface IDataGovResourceClient
{
    Task<IReadOnlyList<MonthlyResource>> GetLatestMonthlyResourcesAsync(int count, CancellationToken cancellationToken);

    Task<Stream> OpenCsvAsync(MonthlyResource resource, CancellationToken cancellationToken);
}
