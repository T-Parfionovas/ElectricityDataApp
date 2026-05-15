using ElectricityData.Domain.Entities;

namespace ElectricityData.Application.Abstractions;

public interface IImportRunRepository
{
    void Add(ImportRunModelEntity importRun);

    Task<IReadOnlyList<ImportRunModelEntity>> GetLatestAsync(int take, CancellationToken cancellationToken);
}
