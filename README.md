# Inventory Discrepancy Investigator

A local inventory app for comparing recorded stock with a physical count. Receipts
are stored as ledger movements, and a count that differs from the ledger opens a
case for review.

The first version supports receipt entry and CSV imports, stock balances, physical
counts, and a Blazor stock desk. Investigation jobs and supervisor approvals are
planned in the [roadmap](docs/ROADMAP.md).

## What it does

- Records receipts once, even when the same source reference is submitted again.
- Imports a CSV as a single transaction and rejects a conflicting reference.
- Calculates stock from the ledger and saves the expected balance with each count.
- Opens a case for a discrepancy and keeps the original count snapshot for review.

## Requirements

- .NET 10 SDK
- Docker with Compose
- PowerShell for the examples below

The app uses ASP.NET Core Minimal APIs, Blazor Interactive Server, MudBlazor,
Npgsql, and PostgreSQL 17. The Compose database listens on localhost port 5433.

## Run locally

From the repository root, start Docker Desktop or your Docker engine, then run:

```powershell
docker compose up -d --wait postgres
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/Inventory.Web -- --urls http://127.0.0.1:5080
```

Open [the stock desk](http://127.0.0.1:5080/). A new database is seeded with
warehouse `MAIN` and product `DEMO-SKU`. Compose keeps the database in a named
volume between runs. Stop the application with Ctrl+C and stop PostgreSQL with
`docker compose stop postgres`.

The supplied credentials are for local development. The app is intended for
localhost and synthetic data.

## Try the workflow

The following example assumes a **fresh database**. Run it from a second
PowerShell terminal while the app is running.

```powershell
$base = 'http://127.0.0.1:5080'
$csv = [IO.File]::ReadAllBytes((Resolve-Path 'samples/receipts-with-duplicate.csv'))

Invoke-RestMethod "$base/imports/receipts" -Method Post -ContentType 'text/csv' -Body $csv
Invoke-RestMethod "$base/imports/receipts" -Method Post -ContentType 'text/csv' -Body $csv
Invoke-RestMethod "$base/warehouses/MAIN/stock/DEMO-SKU"

$count = Invoke-RestMethod "$base/counts" -Method Post -ContentType 'application/json' -InFile 'samples/count-short.json'
$count
Invoke-RestMethod "$base/cases/$($count.caseId)"
```

The first import reads three rows, inserts two, and identifies one duplicate.
The second identifies all three rows as duplicates. The balance is 48 units.
The count records 36 units and opens a case showing the original expected and
observed quantities. Recording a count does not change stock.

You can also record a count from the stock desk and open the resulting case from
the page. Use a new count reference for a new submission. Reusing a reference
with different values returns a conflict.

## HTTP endpoints

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/health/live` | Check that the application is running |
| POST | `/receipts` | Record or replay a receipt |
| POST | `/imports/receipts` | Import receipts as `text/csv` |
| GET | `/warehouses/{warehouse}/stock/{sku}` | Read a ledger balance |
| POST | `/counts` | Record or replay a physical count |
| GET | `/cases/{id}` | Read a discrepancy case |

CSV files use the header `warehouse,sku,sourceReference,quantity`. Uploads are
limited to 256 KiB and 1,000 data rows. Receipt references are unique across
individual submissions and imports. Reusing a reference with different receipt
details returns HTTP 409 and rolls back an entire import.

## Database migrations

Compose applies the SQL files in `database/` when it creates a new volume.
PostgreSQL's initialization scripts do not rerun on an existing volume. If you
have a volume from the original receipt starter, apply the additive count and
case migration once before starting the app:

```powershell
Get-Content -Raw database/002-counts-and-cases.sql | docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U inventory -d inventory
```

Keep existing volumes when upgrading. Use a separate database for tests that
clear data.

## Project guide

- [Architecture and schema](ARCHITECTURE.md) — components, data model, and planned phases
- [Frontend architecture](docs/FRONTEND_ARCHITECTURE.md) — stock desk and case review
- [Basic requirements](docs/BASIC_REQUIREMENTS.md) — contracts and acceptance scenarios
- [Progress](docs/PROGRESS.md) — completed work and verification results
- [Roadmap and workbook](docs/ROADMAP.md) — the build and learning plan
