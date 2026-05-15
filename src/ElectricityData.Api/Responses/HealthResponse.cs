namespace ElectricityData.Api.Responses;

public sealed record HealthResponse(
    string Status,
    string Database,
    int AggregateRows,
    string? LatestImportStatus,
    DateTime? LatestImportFinishedAtUtc);
