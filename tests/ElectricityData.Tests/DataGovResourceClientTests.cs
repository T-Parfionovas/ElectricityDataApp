using System.Net;
using ElectricityData.Application.Options;
using ElectricityData.Infrastructure.DataGovernmentResource;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ElectricityData.Tests;

public sealed class DataGovResourceClientTests
{
    [Fact]
    public async Task GetLatestMonthlyResourcesAsync_discovers_and_orders_download_links()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        const string html = """
            <a href="/media/filer_public/70/98/file/2024-07.csv" download>Atsisiusti</a>
            <a href="/media/filer_public/24/5b/file/2024-08.csv" download>Atsisiusti</a>
            <a href="/media/filer_public/be/39/file/2024-09.csv" download>Atsisiusti</a>
            <a href="/media/filer_public/b2/3d/file/2024-10.csv" download>Atsisiusti</a>
            <a href="/media/filer_public/66/83/file/2024-05.csv" download>Atsisiusti</a>
            """;
        using var httpClient = new HttpClient(new StaticResponseHandler(html));
        var client = new DataGovernmentResourceClient(
            httpClient,
            Options.Create(new ElectricityImportOptions { DatasetUrl = "https://data.gov.lt/datasets/1975/" }),
            NullLogger<DataGovernmentResourceClient>.Instance);

        // Act
        var resources = await client.GetLatestMonthlyResourcesAsync(4, cancellationToken);

        // Assert
        Assert.Equal(["2024-10", "2024-09", "2024-08", "2024-07"], resources.Select(x => x.YearMonth));
        Assert.All(resources, resource => Assert.Equal("data.gov.lt", resource.DownloadUrl.Host));
    }

    [Fact]
    public async Task GetLatestMonthlyResourcesAsync_retries_transient_failures()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        const string html = """
            <a href="/media/filer_public/b2/3d/file/2024-10.csv" download>Atsisiusti</a>
            """;
        using var httpClient = new HttpClient(new TransientHttpRetryHandler(
            Options.Create(new ElectricityImportOptions { HttpRetryAttempts = 1 }),
            NullLogger<TransientHttpRetryHandler>.Instance)
        {
            InnerHandler = new FlakyResponseHandler(html)
        });
        var client = new DataGovernmentResourceClient(
            httpClient,
            Options.Create(new ElectricityImportOptions
            {
                DatasetUrl = "https://data.gov.lt/datasets/1975/",
                HttpRetryAttempts = 1
            }),
            NullLogger<DataGovernmentResourceClient>.Instance);

        // Act
        var resources = await client.GetLatestMonthlyResourcesAsync(4, cancellationToken);

        // Assert
        var resource = Assert.Single(resources);
        Assert.Equal("2024-10", resource.YearMonth);
    }

    private sealed class StaticResponseHandler(string html) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(html)
            });
        }
    }

    private sealed class FlakyResponseHandler(string html) : HttpMessageHandler
    {
        private int _attempt;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            _attempt++;

            return Task.FromResult(_attempt == 1
                ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(html)
                });
        }
    }
}
