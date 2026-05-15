using ElectricityData.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElectricityData.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ElectricityDbContext))]
[Migration("20260512090000_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE IF NOT EXISTS "electricity_aggregates" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_electricity_aggregates" PRIMARY KEY AUTOINCREMENT,
                "YearMonth" TEXT NOT NULL,
                "Region" TEXT NOT NULL,
                "SumPPlus" TEXT NOT NULL,
                "SumPMinus" TEXT NOT NULL,
                "SourceUrl" TEXT NOT NULL,
                "ImportedAtUtc" TEXT NOT NULL
            );
            """);

        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_electricity_aggregates_YearMonth_Region"
            ON "electricity_aggregates" ("YearMonth", "Region");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "electricity_aggregates");
    }
}
