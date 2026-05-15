using System.Globalization;
using System.Text;
using ElectricityData.Application.Abstractions;
using ElectricityData.Application.Models;
using Microsoft.Extensions.Logging;

namespace ElectricityData.Application.Services;

public sealed class ElectricityCsvAggregator(ILogger<ElectricityCsvAggregator> logger) : IElectricityCsvAggregator
{
    private const string ApartmentValue = "Butas";

    public async Task<IReadOnlyList<ElectricityAggregateResult>> AggregateAsync(
        Stream csv,
        MonthlyResource resource,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(csv, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: false);
        var headerLine = await reader.ReadLineAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(headerLine))
        {
            throw new InvalidOperationException($"CSV for {resource.YearMonth} is empty.");
        }

        var delimiter = DetectDelimiter(headerLine);
        var headers = ParseCsvLine(headerLine, delimiter);
        var indexes = CsvColumnIndexes.From(headers, resource.YearMonth);
        var totals = new Dictionary<string, RunningTotal>(StringComparer.OrdinalIgnoreCase);
        var lineNumber = 1;
        var apartmentRows = 0;

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var values = ParseCsvLine(line, delimiter);
            if (values.Count <= indexes.MaxIndex)
            {
                logger.LogWarning(
                    "Skipping malformed row {LineNumber} in {YearMonth}: expected at least {ExpectedColumns} columns, got {ActualColumns}",
                    lineNumber,
                    resource.YearMonth,
                    indexes.MaxIndex + 1,
                    values.Count);
                continue;
            }

            if (!string.Equals(values[indexes.ObjectName], ApartmentValue, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var region = values[indexes.Region].Trim();
            if (string.IsNullOrWhiteSpace(region))
            {
                logger.LogWarning("Skipping apartment row {LineNumber} in {YearMonth} because region is empty", lineNumber, resource.YearMonth);
                continue;
            }

            if (!totals.TryGetValue(region, out var total))
            {
                total = new RunningTotal();
            }

            total.SumPPlus += ParseDecimalOrZero(values[indexes.PPlus]);
            total.SumPMinus += ParseDecimalOrZero(values[indexes.PMinus]);
            totals[region] = total;
            apartmentRows++;
        }

        logger.LogInformation(
            "Aggregated {ApartmentRows} apartment rows for {YearMonth} into {RegionCount} regions",
            apartmentRows,
            resource.YearMonth,
            totals.Count);

        return totals
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new ElectricityAggregateResult(
                resource.YearMonth,
                x.Key,
                x.Value.SumPPlus,
                x.Value.SumPMinus,
                resource.DownloadUrl.ToString()))
            .ToArray();
    }

    private static decimal ParseDecimalOrZero(string value)
    {
        return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 0m;
    }

    private static char DetectDelimiter(string headerLine)
    {
        var commaCount = headerLine.Count(x => x == ',');
        var semicolonCount = headerLine.Count(x => x == ';');

        return semicolonCount > commaCount ? ';' : ',';
    }

    private static IReadOnlyList<string> ParseCsvLine(string line, char delimiter)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var character = line[i];

            if (character == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }

                continue;
            }

            if (character == delimiter && !inQuotes)
            {
                values.Add(current.ToString().Trim().TrimStart('\uFEFF'));
                current.Clear();
                continue;
            }

            current.Append(character);
        }

        values.Add(current.ToString().Trim().TrimStart('\uFEFF'));
        return values;
    }

    private sealed record CsvColumnIndexes(int Region, int ObjectName, int PPlus, int PMinus)
    {
        public int MaxIndex { get; } = Math.Max(Math.Max(Region, ObjectName), Math.Max(PPlus, PMinus));

        public static CsvColumnIndexes From(IReadOnlyList<string> headers, string yearMonth)
        {
            var byName = headers
                .Select((name, index) => new { Name = name.Trim().TrimStart('\uFEFF'), Index = index })
                .ToDictionary(x => x.Name, x => x.Index, StringComparer.OrdinalIgnoreCase);

            return new CsvColumnIndexes(
                FindAny(byName, yearMonth, "TINKLAS"),
                FindAny(byName, yearMonth, "OBT_PAVADINIMAS", "OBJ_PAVADINIMAS"),
                FindAny(byName, yearMonth, "P+"),
                FindAny(byName, yearMonth, "P-"));
        }

        private static int FindAny(IReadOnlyDictionary<string, int> headers, string yearMonth, params string[] names)
        {
            foreach (var name in names)
            {
                if (headers.TryGetValue(name, out var index))
                {
                    return index;
                }
            }

            throw new InvalidOperationException($"CSV for {yearMonth} does not contain required column '{string.Join("' or '", names)}'.");
        }
    }

    private struct RunningTotal
    {
        public decimal SumPPlus { get; set; }

        public decimal SumPMinus { get; set; }
    }
}
