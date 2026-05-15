using ElectricityData.Application.Abstractions;
using ElectricityData.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElectricityData.Infrastructure.Persistence.Repositories;

public sealed class ImportRunRepository(ElectricityDbContext dbContext) : IImportRunRepository
{
    public void Add(ImportRunModelEntity importRun)
    {
        dbContext.ImportRuns.Add(importRun);
    }

    public async Task<IReadOnlyList<ImportRunModelEntity>> GetLatestAsync(int take, CancellationToken cancellationToken)
    {
        return await dbContext.ImportRuns
            .AsNoTracking()
            .OrderByDescending(x => x.StartedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
