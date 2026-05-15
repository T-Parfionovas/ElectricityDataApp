using System.Text;
using ElectricityData.Application.Models;
using ElectricityData.Application.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace ElectricityData.Tests;

public sealed class ElectricityCsvAggregatorTests
{
    [Fact]
    public async Task AggregateAsync_filters_apartments_and_sums_p_plus_and_p_minus_by_region()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        const string csv = """
            TINKLAS,OBT_PAVADINIMAS,OBJ_GV_TIPAS,OBJ_NUMERIS,P+,PL_T,P-
            Vilniaus regiono tinklas,Butas,N,1,1.5,2024-10-01 00:00:00,0.2
            Vilniaus regiono tinklas,Namas,N,2,100,2024-10-01 00:00:00,50
            Kauno regiono tinklas,Butas,Ne GV,3,,2024-10-01 00:00:00,0.3
            Vilniaus regiono tinklas,Butas,N,4,2.25,2024-10-01 01:00:00,
            """;
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var aggregator = new ElectricityCsvAggregator(NullLogger<ElectricityCsvAggregator>.Instance);
        var resource = new MonthlyResource("2024-10", new Uri("https://example.test/2024-10.csv"));

        // Act
        var results = await aggregator.AggregateAsync(stream, resource, cancellationToken);

        // Assert
        Assert.Equal(2, results.Count);

        var vilnius = Assert.Single(results, x => x.Region == "Vilniaus regiono tinklas");
        Assert.Equal(3.75m, vilnius.SumPPlus);
        Assert.Equal(0.2m, vilnius.SumPMinus);

        var kaunas = Assert.Single(results, x => x.Region == "Kauno regiono tinklas");
        Assert.Equal(0m, kaunas.SumPPlus);
        Assert.Equal(0.3m, kaunas.SumPMinus);
    }

    [Theory]
    [InlineData(",", "OBT_PAVADINIMAS", "Butas")]
    [InlineData(";", "OBJ_PAVADINIMAS", "BUTAS")]
    public async Task AggregateAsync_supports_supported_csv_shapes(
        string delimiter,
        string objectNameHeader,
        string apartmentValue)
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var csv = string.Join(Environment.NewLine, [
            $"TINKLAS{delimiter}{objectNameHeader}{delimiter}OBJ_GV_TIPAS{delimiter}OBJ_NUMERIS{delimiter}P+{delimiter}PL_T{delimiter}P-",
            $"Alytaus regiono tinklas{delimiter}{apartmentValue}{delimiter}N{delimiter}1{delimiter}1.25{delimiter}2024-10-01 00:00{delimiter}0.5",
            $"Alytaus regiono tinklas{delimiter}NAMAS{delimiter}N{delimiter}2{delimiter}10{delimiter}2024-10-01 00:00{delimiter}10",
            $"Alytaus regiono tinklas{delimiter}{apartmentValue}{delimiter}N{delimiter}3{delimiter}2.75{delimiter}2024-10-01 01:00{delimiter}0"
        ]);
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var aggregator = new ElectricityCsvAggregator(NullLogger<ElectricityCsvAggregator>.Instance);
        var resource = new MonthlyResource("2024-10", new Uri("https://example.test/2024-10.csv"));

        // Act
        var results = await aggregator.AggregateAsync(stream, resource, cancellationToken);

        // Assert
        var result = Assert.Single(results);
        Assert.Equal("Alytaus regiono tinklas", result.Region);
        Assert.Equal(4.0m, result.SumPPlus);
        Assert.Equal(0.5m, result.SumPMinus);
    }
}
