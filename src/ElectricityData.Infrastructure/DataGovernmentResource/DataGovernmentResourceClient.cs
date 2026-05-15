using ElectricityData.Application.Abstractions;
using System.Text.RegularExpressions;
using ElectricityData.Application.Models;
using ElectricityData.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ElectricityData.Infrastructure.DataGovernmentResource;

public sealed partial class DataGovernmentResourceClient(
    HttpClient httpClient,
    IOptions<ElectricityImportOptions> options,
    ILogger<DataGovernmentResourceClient> logger) : IDataGovResourceClient
{
    public async Task<IReadOnlyList<MonthlyResource>> GetLatestMonthlyResourcesAsync(int count, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        var datasetUri = new Uri(options.Value.DatasetUrl);
        logger.LogInformation("Fetching electricity dataset page from {DatasetUrl}", datasetUri);

        using var response = await httpClient.GetAsync(datasetUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var resources = DownloadLinkRegex()
            .Matches(html)
            .Select(match => new MonthlyResource(
                match.Groups["month"].Value,
                new Uri(datasetUri, match.Groups["href"].Value.Replace("&amp;", "&"))))
            .GroupBy(resource => resource.YearMonth)
            .Select(group => group.First())
            .OrderByDescending(resource => resource.YearMonth, StringComparer.Ordinal)
            .Take(count)
            .ToArray();

        if (resources.Length == 0)
        {
            throw new InvalidOperationException($"No monthly CSV download links were found at {datasetUri}.");
        }

        logger.LogInformation(
            "Discovered {Count} monthly electricity resources: {Months}",
            resources.Length,
            string.Join(", ", resources.Select(x => x.YearMonth)));

        return resources;
    }

    public async Task<Stream> OpenCsvAsync(MonthlyResource resource, CancellationToken cancellationToken)
    {
        logger.LogInformation("Downloading electricity CSV for {YearMonth} from {DownloadUrl}", resource.YearMonth, resource.DownloadUrl);

        var response = await httpClient.GetAsync(resource.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return new ResponseDisposingStream(stream, response);
    }

    private sealed class ResponseDisposingStream(Stream inner, HttpResponseMessage response) : Stream
    {
        public override bool CanRead => inner.CanRead;

        public override bool CanSeek => inner.CanSeek;

        public override bool CanWrite => inner.CanWrite;

        public override long Length => inner.Length;

        public override long Position
        {
            get => inner.Position;
            set => inner.Position = value;
        }

        public override void Flush() => inner.Flush();

        public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);

        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            inner.ReadAsync(buffer, cancellationToken);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            inner.ReadAsync(buffer, offset, count, cancellationToken);

        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);

        public override void SetLength(long value) => inner.SetLength(value);

        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
            inner.WriteAsync(buffer, cancellationToken);

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            inner.WriteAsync(buffer, offset, count, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
                response.Dispose();
            }

            base.Dispose(disposing);
        }

        public override async ValueTask DisposeAsync()
        {
            await inner.DisposeAsync();
            response.Dispose();
            await base.DisposeAsync();
        }
    }

    [GeneratedRegex("href=\"(?<href>/media/filer_public/[^\"]+/(?<month>\\d{4}-\\d{2})\\.csv)\"\\s+download", RegexOptions.IgnoreCase)]
    private static partial Regex DownloadLinkRegex();
}
