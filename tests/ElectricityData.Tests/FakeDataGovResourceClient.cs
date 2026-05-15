using System.Text;
using ElectricityData.Application.Abstractions;
using ElectricityData.Application.Models;

namespace ElectricityData.Tests;

internal sealed class FakeDataGovResourceClient(IReadOnlyDictionary<string, string> csvByMonth) : IDataGovResourceClient
{
    public Task<IReadOnlyList<MonthlyResource>> GetLatestMonthlyResourcesAsync(int count, CancellationToken cancellationToken)
    {
        IReadOnlyList<MonthlyResource> resources = csvByMonth.Keys
            .OrderByDescending(x => x, StringComparer.Ordinal)
            .Take(count)
            .Select(month => new MonthlyResource(month, new Uri($"https://example.test/{month}.csv")))
            .ToArray();

        return Task.FromResult(resources);
    }

    public Task<Stream> OpenCsvAsync(MonthlyResource resource, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(csvByMonth[resource.YearMonth]);
        Stream stream = new MemoryStream(bytes);

        return Task.FromResult(stream);
    }
}
