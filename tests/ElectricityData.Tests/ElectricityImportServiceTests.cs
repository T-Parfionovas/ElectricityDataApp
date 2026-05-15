using ElectricityData.Application.Abstractions;
using ElectricityData.Application.Models;
using ElectricityData.Infrastructure.Persistence;
using ElectricityData.Infrastructure.Persistence.Repositories;
using ElectricityData.Application.Options;
using ElectricityData.Application.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ElectricityData.Domain.Enums;

namespace ElectricityData.Tests;

public sealed class ElectricityImportServiceTests
{
    [Fact]
    public async Task ImportLatestAsync_downloads_latest_resources_and_replaces_monthly_aggregates()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<ElectricityDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new ElectricityDbContext(options);
        await dbContext.Database.MigrateAsync(cancellationToken);

        var resourceClient = new FakeDataGovResourceClient(new Dictionary<string, string>
        {
            ["2024-10"] = """
                TINKLAS,OBT_PAVADINIMAS,OBJ_GV_TIPAS,OBJ_NUMERIS,P+,PL_T,P-
                Vilniaus regiono tinklas,Butas,N,1,1.0,2024-10-01 00:00:00,0.1
                Vilniaus regiono tinklas,Butas,N,2,2.0,2024-10-01 01:00:00,0.2
                Kauno regiono tinklas,Namas,N,3,50.0,2024-10-01 01:00:00,8.0
                """,
            ["2024-09"] = """
                TINKLAS,OBT_PAVADINIMAS,OBJ_GV_TIPAS,OBJ_NUMERIS,P+,PL_T,P-
                Kauno regiono tinklas,Butas,N,4,4.0,2024-09-01 00:00:00,0.4
                """
        });
        var importer = new ElectricityImportService(
            resourceClient,
            new ElectricityCsvAggregator(NullLogger<ElectricityCsvAggregator>.Instance),
            CreateUnitOfWork(dbContext),
            Options.Create(new ElectricityImportOptions()),
            NullLogger<ElectricityImportService>.Instance);

        // Act
        var firstSummary = await importer.ImportLatestAsync(4, cancellationToken);
        var secondSummary = await importer.ImportLatestAsync(4, cancellationToken);

        // Assert
        Assert.Equal(2, firstSummary.StoredAggregateRows);
        Assert.Equal(2, secondSummary.StoredAggregateRows);

        var aggregates = await dbContext.ElectricityAggregates
            .AsNoTracking()
            .OrderBy(x => x.YearMonth)
            .ThenBy(x => x.Region)
            .ToListAsync(cancellationToken);

        Assert.Equal(2, aggregates.Count);
        Assert.Contains(aggregates, x =>
            x.YearMonth == "2024-10" &&
            x.Region == "Vilniaus regiono tinklas" &&
            x.SumPPlus == 3.0m &&
            x.SumPMinus == 0.3m);
        Assert.Contains(aggregates, x =>
            x.YearMonth == "2024-09" &&
            x.Region == "Kauno regiono tinklas" &&
            x.SumPPlus == 4.0m &&
            x.SumPMinus == 0.4m);

        var importRuns = await dbContext.ImportRuns
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        Assert.Equal(2, importRuns.Count);
        Assert.All(importRuns, run => Assert.Equal(ImportRunStatus.Succeeded, run.Status));
        Assert.All(importRuns, run => Assert.Equal(2, run.StoredAggregateRows));
    }

    [Fact]
    public async Task ImportLatestAsync_records_failed_import_run()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<ElectricityDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new ElectricityDbContext(options);
        await dbContext.Database.MigrateAsync(cancellationToken);

        var importer = new ElectricityImportService(
            new FailingDataGovResourceClient(),
            new ElectricityCsvAggregator(NullLogger<ElectricityCsvAggregator>.Instance),
            CreateUnitOfWork(dbContext),
            Options.Create(new ElectricityImportOptions()),
            NullLogger<ElectricityImportService>.Instance);

        // Act
        Func<Task> act = () => importer.ImportLatestAsync(4, cancellationToken);

        // Assert
        await Assert.ThrowsAsync<HttpRequestException>(act);
        var importRun = Assert.Single(await dbContext.ImportRuns.AsNoTracking().ToListAsync(cancellationToken));
        Assert.Equal(ImportRunStatus.Failed, importRun.Status);
        Assert.NotNull(importRun.FinishedAtUtc);
        Assert.Contains("Dataset unavailable", importRun.ErrorMessage);
    }

    private static ElectricityUnitOfWork CreateUnitOfWork(ElectricityDbContext dbContext)
    {
        return new ElectricityUnitOfWork(
            dbContext,
            new ElectricityAggregateRepository(dbContext),
            new ImportRunRepository(dbContext));
    }

    private sealed class FailingDataGovResourceClient : IDataGovResourceClient
    {
        public Task<IReadOnlyList<MonthlyResource>> GetLatestMonthlyResourcesAsync(int count, CancellationToken cancellationToken)
        {
            throw new HttpRequestException("Dataset unavailable");
        }

        public Task<Stream> OpenCsvAsync(MonthlyResource resource, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("OpenCsvAsync should not be called when resource discovery fails.");
        }
    }
}
