namespace ElectricityData.Api.Responses;

public sealed record ElectricityAggregateResponse(
    string YearMonth,
    string Region,
    decimal SumPPlus,
    decimal SumPMinus,
    string SourceUrl,
    DateTime ImportedAtUtc);
