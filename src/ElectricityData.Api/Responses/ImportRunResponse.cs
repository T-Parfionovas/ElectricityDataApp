namespace ElectricityData.Api.Responses;

public sealed record ImportRunResponse(
    int Id,
    DateTime StartedAtUtc,
    DateTime? FinishedAtUtc,
    string Status,
    int RequestedMonths,
    int DiscoveredResources,
    int StoredAggregateRows,
    string DatasetUrl,
    string? ErrorMessage);
