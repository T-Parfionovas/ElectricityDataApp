using ElectricityData.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElectricityData.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ElectricityDbContext))]
[Migration("20260512103000_AddImportRuns")]
public partial class AddImportRuns : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE IF NOT EXISTS "import_runs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_import_runs" PRIMARY KEY AUTOINCREMENT,
                "StartedAtUtc" TEXT NOT NULL,
                "FinishedAtUtc" TEXT NULL,
                "Status" TEXT NOT NULL,
                "RequestedMonths" INTEGER NOT NULL,
                "DiscoveredResources" INTEGER NOT NULL,
                "StoredAggregateRows" INTEGER NOT NULL,
                "DatasetUrl" TEXT NOT NULL,
                "ErrorMessage" TEXT NULL
            );
            """);

        migrationBuilder.Sql("""
            CREATE INDEX IF NOT EXISTS "IX_import_runs_StartedAtUtc"
            ON "import_runs" ("StartedAtUtc");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "import_runs");
    }
}
