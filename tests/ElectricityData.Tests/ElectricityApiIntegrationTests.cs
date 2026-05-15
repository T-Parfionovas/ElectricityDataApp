using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ElectricityData.Application.Abstractions;
using ElectricityData.Api.Auth;
using ElectricityData.Api.Responses;
using ElectricityData.Application.Options;
using ElectricityData.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using ElectricityData.Domain.Enums;

namespace ElectricityData.Tests;

[Collection("Api integration")]
public sealed class ElectricityApiIntegrationTests
{
    private const string TestUserName = "test";
    private const string TestPassword = "test123";

    [Fact]
    public async Task GetAggregates_returns_data_imported_during_startup()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new ElectricityApiFactory();
        using var client = factory.CreateAuthorizedClient();

        await WaitForStartupImportAsync(client, cancellationToken);

        // Act
        var response = await client.GetAsync("/api/electricity/aggregates?yearMonth=2024-10", cancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var aggregates = await response.Content.ReadFromJsonAsync<List<ElectricityAggregateResponse>>(cancellationToken);

        Assert.NotNull(aggregates);
        var aggregate = Assert.Single(aggregates);
        Assert.Equal("2024-10", aggregate.YearMonth);
        Assert.Equal("Klaipedos regiono tinklas", aggregate.Region);
        Assert.Equal(1.5m, aggregate.SumPPlus);
        Assert.Equal(0.4m, aggregate.SumPMinus);
    }

    [Theory]
    [InlineData("2024-00")]
    [InlineData("2024-99")]
    [InlineData("not-a-month")]
    public async Task GetAggregates_rejects_invalid_year_month_filter(string yearMonth)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new ElectricityApiFactory();
        using var client = factory.CreateAuthorizedClient();

        // Act
        var response = await client.GetAsync($"/api/electricity/aggregates?yearMonth={WebUtility.UrlEncode(yearMonth)}", cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAggregates_requires_basic_authentication()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new ElectricityApiFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/electricity/aggregates", cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetImportRuns_returns_startup_import_audit()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new ElectricityApiFactory();
        using var client = factory.CreateAuthorizedClient();

        // Act
        var run = await WaitForStartupImportAsync(client, cancellationToken);

        // Assert
        Assert.Equal(ImportRunStatus.Succeeded.ToString(), run.Status);
        Assert.Equal(1, run.DiscoveredResources);
        Assert.Equal(1, run.StoredAggregateRows);
    }

    [Fact]
    public async Task Health_returns_database_and_latest_import_state()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new ElectricityApiFactory();
        using var client = factory.CreateAuthorizedClient();

        await WaitForStartupImportAsync(client, cancellationToken);

        // Act
        var response = await client.GetAsync("/health", cancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var health = await response.Content.ReadFromJsonAsync<HealthResponse>(cancellationToken);

        Assert.NotNull(health);
        Assert.Equal("ok", health.Status);
        Assert.Equal("reachable", health.Database);
        Assert.Equal(1, health.AggregateRows);
        Assert.Equal("Succeeded", health.LatestImportStatus);
    }

    [Fact]
    public async Task Swagger_document_exposes_basic_auth_scheme()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new ElectricityApiFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/swagger/v1/swagger.json", cancellationToken);

        // Assert
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.DoesNotContain(TestPassword, json);

        using var document = JsonDocument.Parse(json);
        var securityScheme = document.RootElement
            .GetProperty("components")
            .GetProperty("securitySchemes")
            .GetProperty("Basic");

        Assert.Equal("http", securityScheme.GetProperty("type").GetString());
        Assert.Equal("basic", securityScheme.GetProperty("scheme").GetString());

        var documentSecurity = Assert.Single(document.RootElement.GetProperty("security").EnumerateArray());
        Assert.True(documentSecurity.TryGetProperty("Basic", out _));

        var healthSecurity = document.RootElement
            .GetProperty("paths")
            .GetProperty("/health")
            .GetProperty("get")
            .GetProperty("security");

        Assert.Empty(healthSecurity.EnumerateArray());
    }

    private static async Task<ImportRunResponse> WaitForStartupImportAsync(
        HttpClient client,
        CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (DateTime.UtcNow < deadline)
        {
            var runs = await client.GetFromJsonAsync<List<ImportRunResponse>>(
                "/api/electricity/import-runs?take=1",
                cancellationToken);
            var run = runs?.SingleOrDefault();

            if (run?.Status == ImportRunStatus.Succeeded.ToString())
            {
                return run;
            }

            if (run?.Status == ImportRunStatus.Failed.ToString())
            {
                throw new InvalidOperationException($"Startup import failed: {run.ErrorMessage}");
            }

            await Task.Delay(50, cancellationToken);
        }

        throw new TimeoutException("Startup import did not complete in time.");
    }

    private sealed class ElectricityApiFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");

        public HttpClient CreateAuthorizedClient()
        {
            var client = CreateClient();
            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{TestUserName}:{TestPassword}"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Basic",
                credentials);

            return client;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            _connection.Open();

            builder.ConfigureLogging(logging => logging.ClearProviders());

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ElectricityDbContext>>();
                services.RemoveAll<ElectricityDbContext>();
                services.RemoveAll<IDataGovResourceClient>();

                services.AddDbContext<ElectricityDbContext>(options => options.UseSqlite(_connection));
                services.AddSingleton<IDataGovResourceClient>(new FakeDataGovResourceClient(new Dictionary<string, string>
                {
                    ["2024-10"] = """
                        TINKLAS,OBT_PAVADINIMAS,OBJ_GV_TIPAS,OBJ_NUMERIS,P+,PL_T,P-
                        Klaipedos regiono tinklas,Butas,N,1,1.0,2024-10-01 00:00:00,0.1
                        Klaipedos regiono tinklas,Butas,N,2,0.5,2024-10-01 01:00:00,0.3
                        Klaipedos regiono tinklas,Namas,N,3,100.0,2024-10-01 01:00:00,9.9
                        """
                }));
                services.Configure<ElectricityImportOptions>(options =>
                {
                    options.LastMonths = 4;
                    options.RunOnStartup = true;
                });
                services.Configure<BasicAuthenticationOptions>(options =>
                {
                    options.UserName = TestUserName;
                    options.Password = TestPassword;
                });
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _connection.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

[CollectionDefinition("Api integration", DisableParallelization = true)]
public sealed class ApiIntegrationCollection;
