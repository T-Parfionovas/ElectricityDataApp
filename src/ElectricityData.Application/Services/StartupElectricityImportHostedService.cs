using ElectricityData.Application.Abstractions;
using ElectricityData.Application.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ElectricityData.Application.Services;

public sealed class StartupElectricityImportHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<ElectricityImportOptions> options,
    ILogger<StartupElectricityImportHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.RunOnStartup)
        {
            logger.LogInformation("Startup electricity import is disabled");
            return;
        }

        using var scope = scopeFactory.CreateScope();
        var importer = scope.ServiceProvider.GetRequiredService<IElectricityImportService>();

        try
        {
            logger.LogInformation("Starting electricity import for the latest {MonthCount} month(s)", options.Value.LastMonths);
            var summary = await importer.ImportLatestAsync(options.Value.LastMonths, stoppingToken);
            var elapsed = summary.FinishedAtUtc - summary.StartedAtUtc;
            logger.LogInformation(
                "Startup electricity import completed with run {ImportRunId}; discovered {DiscoveredResources} resource(s), stored {StoredRows} aggregate rows in {ElapsedMilliseconds} ms",
                summary.ImportRunId,
                summary.DiscoveredResources,
                summary.StoredAggregateRows,
                elapsed.TotalMilliseconds);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested && !options.Value.FailStartupOnImportError)
        {
            logger.LogError(ex, "Startup electricity import failed; continuing to serve existing data");
        }
    }
}
