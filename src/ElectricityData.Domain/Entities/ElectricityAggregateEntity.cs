namespace ElectricityData.Domain.Entities;

public sealed class ElectricityAggregateEntity
{
    public int Id { get; set; }

    public required string YearMonth { get; set; }

    public required string Region { get; set; }

    public decimal SumPPlus { get; set; }

    public decimal SumPMinus { get; set; }

    public required string SourceUrl { get; set; }

    public DateTime ImportedAtUtc { get; set; }
}
