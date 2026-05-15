namespace ElectricityData.Application.Models;

public sealed record ElectricityImportSummary(
    int ImportRunId,
    int StoredAggregateRows,
    int DiscoveredResources,
    DateTime StartedAtUtc,
    DateTime FinishedAtUtc);
