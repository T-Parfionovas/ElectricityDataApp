namespace ElectricityData.Application.Models;

public sealed record ElectricityAggregateResult(
    string YearMonth,
    string Region,
    decimal SumPPlus,
    decimal SumPMinus,
    string SourceUrl);
