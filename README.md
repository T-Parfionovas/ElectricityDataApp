# Electricity Data

ASP.NET Core API for importing Lithuanian electricity dataset CSV files from data.gov.lt, aggregating apartment consumption by month and region, and exposing the stored results through authenticated HTTP endpoints.

## Prerequisites

- .NET SDK 10.0.203 or newer compatible SDK. The expected SDK is defined in `global.json`.
- Docker Desktop, optional, if you want to run the API in a container.

## Solution Structure

- `src/ElectricityData.Api`  
  ASP.NET Core web API. Owns HTTP endpoints, Swagger, Basic authentication, startup configuration, exception handling, and application bootstrapping.

- `src/ElectricityData.Application`  
  Application layer. Owns import orchestration, startup import hosted service, CSV parsing and aggregation rules, and application abstractions used by the API and infrastructure.

- `src/ElectricityData.Domain`  
  Domain layer. Owns core entities and enums such as electricity aggregates and import run status.

- `src/ElectricityData.Infrastructure`  
  Infrastructure layer. Owns SQLite persistence, EF Core migrations, repositories, unit of work, data.gov.lt HTTP client, HTTP retry handling, and database transient retry handling.

- `tests/ElectricityData.Tests`  
  Automated tests for API behavior, import flow, CSV aggregation, data.gov.lt resource parsing, and database migrations.

## Configuration

The main configuration file is `src/ElectricityData.Api/appsettings.json`.

Important settings:

- `ConnectionStrings:Electricity` - SQLite database connection string.
- `ElectricityImport:DatasetUrl` - data.gov.lt dataset page used to discover monthly CSV files.
- `ElectricityImport:LastMonths` - number of latest monthly resources imported on startup.
- `ElectricityImport:RunOnStartup` - enables or disables startup import.
- `ElectricityImport:FailStartupOnImportError` - controls whether the API should fail startup if import fails.
- `ElectricityImport:HttpTimeoutSeconds` - HTTP timeout for dataset and CSV downloads.
- `ElectricityImport:HttpRetryAttempts` - retry count for transient HTTP failures.
- `Authentication:Basic:UserName` and `Authentication:Basic:Password` - credentials for protected API endpoints.

Development credentials are overridden in `src/ElectricityData.Api/appsettings.Development.json`:

```text
username: test
password: test123
```

## Run Locally

Restore packages:

```powershell
dotnet restore ElectricityData.sln
```

Run the API:

```powershell
dotnet run --project src\ElectricityData.Api\ElectricityData.Api.csproj
```

The development launch profile uses:

- `https://localhost:62033`
- `http://localhost:62034`

Swagger is available at:

```text
https://localhost:62033/swagger
```

On startup, the API applies EF Core migrations automatically and, by default, imports the latest configured months from data.gov.lt.

## Run With Docker

Build and start the container:

```powershell
docker compose up --build
```

The API is exposed at:

```text
http://localhost:8080
```

Docker Compose stores the SQLite database in the `electricity-data` named volume and configures Basic authentication as:

```text
username: test
password: test123
```

Stop the container:

```powershell
docker compose down
```

## API Endpoints

Health check, no authentication required:

```http
GET /health
```

Get aggregate electricity data, Basic authentication required:

```http
GET /api/electricity/aggregates
GET /api/electricity/aggregates?yearMonth=2024-10
GET /api/electricity/aggregates?yearMonth=2024-10&region=Vilniaus
```

Get latest import run audit records, Basic authentication required:

```http
GET /api/electricity/import-runs
GET /api/electricity/import-runs?take=10
```

Example request:

```powershell
curl -u test:test123 "https://localhost:62033/api/electricity/aggregates?yearMonth=2024-10"
```

## Tests

Run all tests:

```powershell
dotnet test ElectricityData.sln
```

Run tests without restoring packages again:

```powershell
dotnet test ElectricityData.sln --no-restore
```

## Database And Migrations

The application uses SQLite through EF Core. Migrations live in:

```text
src/ElectricityData.Infrastructure/Persistence/Migrations
```

At runtime, migrations are applied automatically during API startup by `ApplyInfrastructureMigrationsAsync`.

The design-time factory uses:

```text
Data Source=storage/electricity-design.db
```

Container runtime uses:

```text
Data Source=/app/data/electricity.db
```

## Overall Flow

1. The API starts and binds configuration.
2. Infrastructure applies SQLite migrations.
3. The startup hosted service imports the latest configured monthly CSV files if `RunOnStartup` is enabled.
4. The infrastructure HTTP client discovers monthly CSV links from data.gov.lt and retries transient HTTP failures.
5. The application layer parses CSV rows, keeps apartment rows, and aggregates `P+` and `P-` values by region.
6. The infrastructure layer replaces stored aggregate rows for each imported month and records an import run audit entry.
7. Authenticated API endpoints expose aggregate data and import run history.
