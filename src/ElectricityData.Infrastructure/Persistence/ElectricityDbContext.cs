using ElectricityData.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ElectricityData.Infrastructure.Persistence;

public sealed class ElectricityDbContext(DbContextOptions<ElectricityDbContext> options) : DbContext(options)
{
    public DbSet<ElectricityAggregateEntity> ElectricityAggregates => Set<ElectricityAggregateEntity>();

    public DbSet<ImportRunModelEntity> ImportRuns => Set<ImportRunModelEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ElectricityAggregateEntity>(entity =>
        {
            entity.ToTable("electricity_aggregates");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.YearMonth)
                .HasMaxLength(7)
                .IsRequired();

            entity.Property(x => x.Region)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.SumPPlus)
                .HasPrecision(18, 4);

            entity.Property(x => x.SumPMinus)
                .HasPrecision(18, 4);

            entity.Property(x => x.SourceUrl)
                .HasMaxLength(1_000)
                .IsRequired();

            entity.Property(x => x.ImportedAtUtc)
                .IsRequired();

            entity.HasIndex(x => new { x.YearMonth, x.Region })
                .IsUnique();
        });

        modelBuilder.Entity<ImportRunModelEntity>(entity =>
        {
            entity.ToTable("import_runs");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.DatasetUrl)
                .HasMaxLength(1_000)
                .IsRequired();

            entity.Property(x => x.ErrorMessage)
                .HasMaxLength(2_000);

            entity.Property(x => x.StartedAtUtc)
                .IsRequired();

            entity.HasIndex(x => x.StartedAtUtc);
        });
    }
}
