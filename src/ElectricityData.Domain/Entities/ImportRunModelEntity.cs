using ElectricityData.Domain.Enums;

namespace ElectricityData.Domain.Entities;

public sealed class ImportRunModelEntity
{
    public int Id { get; set; }

    public DateTime StartedAtUtc { get; set; }

    public DateTime? FinishedAtUtc { get; set; }

    public ImportRunStatus Status { get; set; }

    public int RequestedMonths { get; set; }

    public int DiscoveredResources { get; set; }

    public int StoredAggregateRows { get; set; }

    public required string DatasetUrl { get; set; }

    public string? ErrorMessage { get; set; }
}
