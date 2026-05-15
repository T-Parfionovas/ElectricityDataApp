using ElectricityData.Application.Abstractions;
using ElectricityData.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElectricityData.Infrastructure.Persistence.Repositories;

public sealed class ElectricityAggregateRepository(ElectricityDbContext dbContext) : IElectricityAggregateRepository
{
    public async Task<IReadOnlyList<ElectricityAggregateEntity>> GetAsync(
        string? yearMonth,
        string? region,
        CancellationToken cancellationToken)
    {
        var query = dbContext.ElectricityAggregates.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(yearMonth))
        {
            query = query.Where(x => x.YearMonth == yearMonth);
        }

        if (!string.IsNullOrWhiteSpace(region))
        {
            query = query.Where(x => x.Region == region);
        }

        return await query
            .OrderByDescending(x => x.YearMonth)
            .ThenBy(x => x.Region)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken)
    {
        return dbContext.ElectricityAggregates.CountAsync(cancellationToken);
    }

    public async Task ReplaceMonthAsync(
        string yearMonth,
        IEnumerable<ElectricityAggregateEntity> aggregates,
        CancellationToken cancellationToken)
    {
        await dbContext.ElectricityAggregates
            .Where(x => x.YearMonth == yearMonth)
            .ExecuteDeleteAsync(cancellationToken);

        dbContext.ElectricityAggregates.AddRange(aggregates);
    }
}
