using ElectricityData.Application.Abstractions;
using ElectricityData.Application.Options;
using ElectricityData.Infrastructure.DataGovernmentResource;
using ElectricityData.Infrastructure.Persistence;
using ElectricityData.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ElectricityData.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Electricity")
            ?? "Data Source=/app/data/electricity.db";

        services.AddDbContext<ElectricityDbContext>(options => options.UseSqlite(
            connectionString,
            sqliteOptions => sqliteOptions.ExecutionStrategy(dependencies => new SqliteTransientExecutionStrategy(dependencies))));
        services.AddScoped<IElectricityAggregateRepository, ElectricityAggregateRepository>();
        services.AddScoped<IImportRunRepository, ImportRunRepository>();
        services.AddScoped<IUnitOfWork, ElectricityUnitOfWork>();

        services.AddTransient<TransientHttpRetryHandler>();
        services.AddHttpClient<IDataGovResourceClient, DataGovernmentResourceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<ElectricityImportOptions>>().Value;
            httpClient.Timeout = TimeSpan.FromSeconds(options.HttpTimeoutSeconds);
        })
        .AddHttpMessageHandler<TransientHttpRetryHandler>();

        return services;
    }

    public static async Task ApplyInfrastructureMigrationsAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ElectricityDbContext>();

        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
