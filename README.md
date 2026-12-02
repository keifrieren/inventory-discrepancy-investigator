# Inventory Discrepancy Investigator

The app records receipts and physical counts, shows ledger balances, and opens cases when counts differ. The [architecture](ARCHITECTURE.md) covers CSV imports, count discrepancies, investigations, and approvals.

## Start in VS Code

Open this folder in VS Code. Start Docker Desktop or your local Docker engine. Install the .NET 10 SDK if needed. From the integrated PowerShell terminal, run

```powershell
docker compose up -d --wait postgres
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/Inventory.Web -- --urls http://127.0.0.1:5080
```

Compose initializes the schema and seeds warehouse `MAIN` and product `DEMO-SKU` when the database volume is first created. This development app is intended for localhost and uses a local database password. Configure real credentials outside source control before deploying.

## Verify the receipt flow

From a second PowerShell terminal, run

```powershell
$base = 'http://127.0.0.1:5080'
$receipt = @{
    warehouse = 'MAIN'
    sku = 'DEMO-SKU'
    sourceReference = 'receipt-demo-001'
    quantity = 12
}
Invoke-WebRequest "$base/health/live"
Invoke-WebRequest "$base/receipts" -Method Post -ContentType 'application/json' -Body ($receipt | ConvertTo-Json)
Invoke-WebRequest "$base/receipts" -Method Post -ContentType 'application/json' -Body ($receipt | ConvertTo-Json)
Invoke-RestMethod "$base/warehouses/MAIN/stock/DEMO-SKU"
```

On a fresh database, expect HTTP `201` for the first submission, HTTP `200` with the same movement ID for the replay, and a balance of 12. Change the quantity while keeping the source reference and expect HTTP `409`.

The next backend change is to reuse the receipt write from a CSV importer.

## Build and learn with T3 Code

Open [T3_START_HERE.md](T3_START_HERE.md) for the handoff prompt. The [basic requirements](docs/BASIC_REQUIREMENTS.md) define the next deliverable. The [roadmap](docs/ROADMAP.md) links the learning notes and the later agent, UI, and DevOps milestones.

## Open the stock desk

Open <http://127.0.0.1:5080/> after starting the app. The page uses the seeded **MAIN / DEMO-SKU**. Post a receipt through the API to set up stock, refresh the dashboard, and enter a count below that balance. The case link opens the persisted count snapshot. Retry with the same count reference and quantity to see the original result.

Compose applies both scripts on a fresh volume. For a volume created by the original receipt starter, start PostgreSQL and apply the new, additive migration from the project root before starting the app.

```powershell
Get-Content -Raw database/002-counts-and-cases.sql | docker compose exec -T postgres psql -v ON_ERROR_STOP=1 -U inventory -d inventory
```

Read [Frontend architecture](docs/FRONTEND_ARCHITECTURE.md) for the component map and the remaining supervisor features.
