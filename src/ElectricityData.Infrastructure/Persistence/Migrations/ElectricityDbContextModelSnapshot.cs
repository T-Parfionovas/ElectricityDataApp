using System;
using ElectricityData.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace ElectricityData.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ElectricityDbContext))]
partial class ElectricityDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder.HasAnnotation("ProductVersion", "10.0.7");

        modelBuilder.Entity("ElectricityData.Domain.Models.ElectricityAggregateModel", entity =>
        {
            entity.Property<int>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("INTEGER")
                .HasAnnotation("Sqlite:Autoincrement", true);

            entity.Property<DateTime>("ImportedAtUtc")
                .HasColumnType("TEXT");

            entity.Property<string>("Region")
                .IsRequired()
                .HasMaxLength(200)
                .HasColumnType("TEXT");

            entity.Property<string>("SourceUrl")
                .IsRequired()
                .HasMaxLength(1000)
                .HasColumnType("TEXT");

            entity.Property<decimal>("SumPMinus")
                .HasPrecision(18, 4)
                .HasColumnType("TEXT");

            entity.Property<decimal>("SumPPlus")
                .HasPrecision(18, 4)
                .HasColumnType("TEXT");

            entity.Property<string>("YearMonth")
                .IsRequired()
                .HasMaxLength(7)
                .HasColumnType("TEXT");

            entity.HasKey("Id");

            entity.HasIndex("YearMonth", "Region")
                .IsUnique();

            entity.ToTable("electricity_aggregates");
        });

        modelBuilder.Entity("ElectricityData.Domain.Models.ImportRunModel", entity =>
        {
            entity.Property<int>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("INTEGER")
                .HasAnnotation("Sqlite:Autoincrement", true);

            entity.Property<string>("DatasetUrl")
                .IsRequired()
                .HasMaxLength(1000)
                .HasColumnType("TEXT");

            entity.Property<int>("DiscoveredResources")
                .HasColumnType("INTEGER");

            entity.Property<string>("ErrorMessage")
                .HasMaxLength(2000)
                .HasColumnType("TEXT");

            entity.Property<DateTime?>("FinishedAtUtc")
                .HasColumnType("TEXT");

            entity.Property<int>("RequestedMonths")
                .HasColumnType("INTEGER");

            entity.Property<DateTime>("StartedAtUtc")
                .HasColumnType("TEXT");

            entity.Property<string>("Status")
                .IsRequired()
                .HasMaxLength(30)
                .HasColumnType("TEXT");

            entity.Property<int>("StoredAggregateRows")
                .HasColumnType("INTEGER");

            entity.HasKey("Id");

            entity.HasIndex("StartedAtUtc");

            entity.ToTable("import_runs");
        });
#pragma warning restore 612, 618
    }
}
