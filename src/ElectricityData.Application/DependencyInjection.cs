using ElectricityData.Application.Abstractions;
using ElectricityData.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ElectricityData.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IElectricityCsvAggregator, ElectricityCsvAggregator>();
        services.AddScoped<IElectricityImportService, ElectricityImportService>();
        services.AddHostedService<StartupElectricityImportHostedService>();

        return services;
    }
}
