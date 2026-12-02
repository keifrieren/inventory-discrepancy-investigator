# Progress

| Task | Status | Verification |
| --- | --- | --- |
| Receipt and balance starter | Implemented | Prior starter build had zero errors or warnings. Real PostgreSQL smoke checks covered concurrent identical submissions, changed payload conflict, and one ledger row. Re-run as the handoff baseline. |
| Basic CSV import | Queued | Use both fixtures and check ledger rows. |
| Basic counts and cases | Implemented | See the latest verification entry below. |
| End-to-end verification and run instructions | Queued | Execute all acceptance scenarios in Basic Requirements. |

## Update after each task

Record the task, changed files, exact verification commands and results, an explanation of one decision, and the next step. Distinguish checks you ran from checks still pending.

## Blazor stock desk and physical counts

- Added the Blazor stock desk and case detail, the shared count use case, and migration 002.
- The .NET 10 build completed with zero warnings and errors using `dotnet build src/Inventory.Web --nologo`.
- Smoke checks against PostgreSQL 17 verified receipt replay, one case for simultaneous submissions of the same count, a matching count with no case, a changed payload returning 409, and a replay preserving expected stock of 48 after live stock increased to 50.
- The dashboard and detail routes rendered HTML and their referenced CSS and scripts returned successfully. Verification covered HTTP and rendered output.
- Learning note: the UI and API call the same method. Unique references and statement snapshots protect both entry points even if the UI button is bypassed.
- Next task: add transactional CSV import and run the remaining fixture acceptance scenarios.

## B01 — Receipt baseline

- Application behavior and API contracts were left as supplied. Inspected the route registration, receipt handler, balance query, and ledger migration. This folder has no Git metadata, so `git status --short` could not report a diff.
- `dotnet --list-sdks` returned no SDKs. `dotnet build src/Inventory.Web --nologo` stopped before compilation because the SDK was missing. A portable .NET 10 SDK download was started outside the repository.
- `docker desktop start --timeout 30` succeeded. `docker info --format '{{.ServerVersion}}'` then returned `29.8.2`.
- `docker compose -p inventory-baseline-b01 run -d --no-deps --name inventory-baseline-b01-db -p 127.0.0.1:55433:5432 postgres` created a separate network and volume and began pulling PostgreSQL 17. No container was visible yet in `docker ps -a --filter name=inventory-baseline-b01-db` at the last check.
- Still unverified: compilation, database startup and migrations, HTTP health, receipt creation and replay, changed-payload conflict, and the resulting balance. The results above do not supersede the prior starter verification.
- Learning note: PostgreSQL enforces one movement per source reference. After losing an insert race, the receipt handler reads the winning row to distinguish a replay from a different payload.
- Next: finish B01 with the README receipt walkthrough against the isolated database on port 55433, then begin B02, transactional CSV import.

### B01 follow-up

- The isolated Compose run exited 0. `docker inspect --format '{{.State.Health.Status}}' inventory-baseline-b01-db` returned `healthy`. `docker exec inventory-baseline-b01-db psql -U inventory -d inventory -c '\dt'` listed all five expected tables, including the ledger and the count/case tables.
- Piped a transaction into `docker exec -i inventory-baseline-b01-db psql -v ON_ERROR_STOP=1 -U inventory -d inventory`. Ran the statement below twice. The first returned ID 1 and the second returned no row. The aggregate returned one movement and quantity 12. Rolled back the transaction.

  ```sql
  BEGIN;
  -- Run this INSERT twice in the same transaction.
  INSERT INTO stock_movements (warehouse_code, sku, source_reference, quantity_delta)
  VALUES ('MAIN', 'DEMO-SKU', 'baseline-sql-check', 12)
  ON CONFLICT (source_reference) DO NOTHING RETURNING id;
  SELECT count(*) AS movements, sum(quantity_delta) AS quantity
  FROM stock_movements WHERE source_reference = 'baseline-sql-check';
  ROLLBACK;
  ```

- The portable SDK download remained incomplete. A resume attempt with `curl.exe -fsSL -C -` returned exit 33 because the download endpoint did not accept the range request. Started a fresh download from Microsoft's builds endpoint. Compilation and the HTTP smoke checks are still pending. Next complete B01, then B02.

### B01 complete

- `& "$env:LOCALAPPDATA/InventoryBaseline/dotnet/dotnet.exe" build src/Inventory.Web --nologo` exited 0 with zero warnings and zero errors.
- Set `ConnectionStrings__Inventory` to the Compose development connection string with port 55433, then ran `& "$env:LOCALAPPDATA/InventoryBaseline/dotnet/dotnet.exe" src/Inventory.Web/bin/Debug/net10.0/Inventory.Web.dll --urls http://127.0.0.1:55080`.
- Against that URL, ran `Invoke-RestMethod "$base/health/live"` (alive), then twice ran `Invoke-WebRequest "$base/receipts" -UseBasicParsing -Method Post -ContentType application/json -Body ($receipt | ConvertTo-Json)` with warehouse MAIN, SKU DEMO-SKU, source reference b01-http-baseline, and quantity 12. The responses were 201 and 200, both with movement ID 3. Repeating the command with quantity 13 returned 409. `Invoke-RestMethod "$base/warehouses/MAIN/stock/DEMO-SKU"` returned quantity 12.
- `docker exec inventory-baseline-b01-db psql -U inventory -d inventory -c "SELECT count(*), sum(quantity_delta) FROM stock_movements WHERE source_reference = 'b01-http-baseline'"` returned one row in the ledger totaling 12 units. Stopped the app after verification and retained the isolated database.
- Concurrent HTTP receipts, counts, and cases were outside this baseline check. Next segment is B02, transactional CSV import, followed by the complete acceptance checks. Use a fresh database for fixture totals because B01 left a receipt in its isolated volume.

## B02 - Transactional receipt CSV import

- Program.cs registers POST /imports/receipts. ReceiptImports.cs bounds and validates the UTF-8 file before opening PostgreSQL. It sorts by source reference and applies the rows in one read-committed transaction. ReceiptWriter.cs holds the validation and ledger write shared with InventoryEndpoints.cs. No migration was needed.
- Started a fresh PostgreSQL 17 database with `docker compose -p inventory-import-b02 run -d --no-deps --name inventory-import-b02-db -p 127.0.0.1:55434:5432 postgres`. Between retries, reset only this isolated database with `docker exec inventory-import-b02-db psql -v ON_ERROR_STOP=1 -U inventory -d inventory -c 'TRUNCATE discrepancy_cases, physical_counts, stock_movements RESTART IDENTITY'`.
- Ran `& "$env:LOCALAPPDATA/InventoryBaseline/dotnet/dotnet.exe" build src/Inventory.Web --nologo`. Exit 0, zero warnings and errors.
- Ran `& ./verify-b02.ps1`. Exit 0. First upload read 3, inserted 2, and found 1 duplicate. Replay read 3, inserted 0, and found 3 duplicates. The conflict returned 409. Direct SQL found only basic-receipt-001 (30) and basic-receipt-002 (18), so the new row in the conflict fixture was rolled back. POST /counts returned 201 and GET /cases/1 returned Open, expected 48, observed 36. SQL found exactly one case and the stock endpoint still returned 48.
- The same script checked optional BOM, quoted fields, CRLF, LF, escaped quotes, embedded LF, malformed CSV, unknown SKU, unsupported media type, oversized body, and single-receipt replay and conflict against imported stock.
- Learning note: committing only after the last successful row means a conflict can discard earlier inserts. The unique ledger reference still decides which write wins across both HTTP entry points.
- Still unverified: overlapping uploads and concurrent receipt writes, count retries and later-stock snapshots, and exact row-count and byte-limit boundaries. Next segment is the remaining Basic Requirements acceptance checks.

## A01 - Backend architecture foundation

- Added current component and entity diagrams, proposed later relationships, and the
  phase sequence to ARCHITECTURE.md. Existing migrations and API behavior are unchanged.
- Inspected database/001-ledger.sql, database/002-counts-and-cases.sql and
  src/Inventory.Web/Discrepancies.cs against the diagrams. The ledger currently allows
  positive movements only and counts do not yet store a revision.
- Verification: `Get-Content database/*.sql,src/Inventory.Web/Discrepancies.cs` completed.
  Documentation-only change; application tests were not rerun.
- Git status and remote inspection reported that this folder is not a Git repository.
  Publishing awaits identification of the desired GitHub owner and commit identity.
- Next: finish the remaining basic acceptance checks, then design the additive signed
  ledger migration and transfer transaction.

## D01 - README and local walkthrough

- Reworked README.md to describe the current features, prerequisites, local startup,
  CSV-to-case walkthrough, endpoint contracts, migrations, and project documentation.
- `& "$env:LOCALAPPDATA/InventoryBaseline/dotnet/dotnet.exe" build src/Inventory.Web --nologo`
  succeeded with zero warnings and errors.
- Started the existing isolated container with `docker start inventory-import-b02-db`.
  The first `docker exec inventory-import-b02-db createdb -U inventory inventory_readme_check`
  attempt failed because PostgreSQL was still starting. Retrying succeeded. Applied
  database/001-ledger.sql and database/002-counts-and-cases.sql with `docker exec -i
  inventory-import-b02-db psql -v ON_ERROR_STOP=1 -U inventory -d inventory_readme_check`.
- Started the built app on port 55082 with ConnectionStrings__Inventory pointing at
  the new isolated database on port 55434. Ran the README's Invoke-RestMethod
  walkthrough against that port. The first import returned 3/2/1, replay returned
  3/0/3, balance was 48, and case 1 was Open with expected 48 and observed 36.
  The app process was stopped and the isolated database retained.
- Learning note: the import and individual receipt endpoint share the receipt writer,
  so a source reference has the same replay rule through either route.
- Still unverified: the exact default-port startup instructions on this run and the
  remaining concurrency and upload-boundary scenarios. Next: complete those basic
  acceptance checks before the signed-ledger phase.
