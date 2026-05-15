using ElectricityData.Application.Abstractions;
using ElectricityData.Application.Models;
using ElectricityData.Application.Options;
using ElectricityData.Domain.Enums;
using ElectricityData.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ElectricityData.Application.Services;

public sealed class ElectricityImportService(
    IDataGovResourceClient resourceClient,
    IElectricityCsvAggregator aggregator,
    IUnitOfWork unitOfWork,
    IOptions<ElectricityImportOptions> options,
    ILogger<ElectricityImportService> logger) : IElectricityImportService
{
    private const int MaxErrorMessageLength = 2_000;

    public async Task<ElectricityImportSummary> ImportLatestAsync(int months, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(months);

        var importRun = new ImportRunModelEntity
        {
            StartedAtUtc = DateTime.UtcNow,
            Status = ImportRunStatus.Running,
            RequestedMonths = months,
            DatasetUrl = options.Value.DatasetUrl
        };
        unitOfWork.ImportRuns.Add(importRun);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        IReadOnlyList<MonthlyResource> resources = [];
        var aggregatesByMonth = new List<(MonthlyResource Resource, IReadOnlyList<ElectricityAggregateResult> Aggregates)>();
        var totalRows = 0;

        try
        {
            resources = await resourceClient.GetLatestMonthlyResourcesAsync(months, cancellationToken);

            foreach (var resource in resources)
            {
                await using var csv = await resourceClient.OpenCsvAsync(resource, cancellationToken);
                var aggregates = await aggregator.AggregateAsync(csv, resource, cancellationToken);
                aggregatesByMonth.Add((resource, aggregates));
                totalRows += aggregates.Count;
            }

            var finishedAtUtc = DateTime.UtcNow;

            await unitOfWork.ExecuteInTransactionAsync(async transactionCancellationToken =>
            {
                foreach (var (resource, aggregates) in aggregatesByMonth)
                {
                    var aggregateModels = aggregates.Select(x => new ElectricityAggregateEntity
                    {
                        YearMonth = x.YearMonth,
                        Region = x.Region,
                        SumPPlus = x.SumPPlus,
                        SumPMinus = x.SumPMinus,
                        SourceUrl = x.SourceUrl,
                        ImportedAtUtc = importRun.StartedAtUtc
                    });

                    await unitOfWork.ElectricityAggregates.ReplaceMonthAsync(
                        resource.YearMonth,
                        aggregateModels,
                        transactionCancellationToken);
                }

                importRun.Status = ImportRunStatus.Succeeded;
                importRun.FinishedAtUtc = finishedAtUtc;
                importRun.DiscoveredResources = resources.Count;
                importRun.StoredAggregateRows = totalRows;

                await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            }, cancellationToken);

            logger.LogInformation(
                "Import run {ImportRunId} stored {StoredRows} aggregate rows for {MonthCount} month(s)",
                importRun.Id,
                totalRows,
                resources.Count);

            return new ElectricityImportSummary(
                importRun.Id,
                totalRows,
                resources.Count,
                importRun.StartedAtUtc,
                finishedAtUtc);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            importRun.Status = ImportRunStatus.Failed;
            importRun.FinishedAtUtc = DateTime.UtcNow;
            importRun.DiscoveredResources = resources.Count;
            importRun.StoredAggregateRows = totalRows;
            importRun.ErrorMessage = Truncate(ex.Message, MaxErrorMessageLength);

            try
            {
                await unitOfWork.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception auditException)
            {
                logger.LogError(auditException, "Failed to persist failed import run audit record");
            }

            logger.LogError(ex, "Import run {ImportRunId} failed", importRun.Id);
            throw;
        }
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
