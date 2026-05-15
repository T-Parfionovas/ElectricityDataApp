using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ElectricityData.Infrastructure.Persistence;

public sealed class ElectricityDbContextDesignTimeFactory : IDesignTimeDbContextFactory<ElectricityDbContext>
{
    public ElectricityDbContext CreateDbContext(string[] _)
    {
        Directory.CreateDirectory("storage");

        var options = new DbContextOptionsBuilder<ElectricityDbContext>()
            .UseSqlite("Data Source=storage/electricity-design.db")
            .Options;

        return new ElectricityDbContext(options);
    }
}
