using ElectricityData.Application.Models;

namespace ElectricityData.Application.Abstractions;

public interface IElectricityImportService
{
    Task<ElectricityImportSummary> ImportLatestAsync(int months, CancellationToken cancellationToken);
}
