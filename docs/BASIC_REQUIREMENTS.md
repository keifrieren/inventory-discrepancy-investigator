# First delivery

Deliver an end-to-end local demo in this order. The existing C# receipt and balance endpoints provide the starting point. Use ASP.NET Core Minimal APIs, Npgsql, PostgreSQL 17, and Docker Compose.

## 1. Confirm the baseline

- Build the starter, start PostgreSQL, and exercise `/health/live`, `POST /receipts`, and the stock balance endpoint.
- Record the build and smoke-test result in [PROGRESS.md](PROGRESS.md).
- Preserve the receipt contract, including the original movement ID on replay. Keep POST success, duplicate, and conflict responses compatible.

## 2. Import receipts from CSV

**Endpoint** `POST /imports/receipts` accepts UTF-8 `text/csv` with header `warehouse,sku,sourceReference,quantity`. Support valid quotes, escaped quotes, LF and CRLF, and an optional UTF-8 BOM. Accept a maximum of 256 KiB and 1,000 data rows. A row is one receipt. Require a positive 32-bit integer quantity and reuse the existing receipt identifiers and validation rules. Use a parser with tests for its accepted CSV syntax.

- Validate before writing where practical and apply the batch in one database transaction. Return `200` with `rowsRead`, `inserted`, and `duplicates` for success. Identical repeats inside the same file and across files count as duplicates.
- Use the existing globally unique source reference. An identical reference and payload is a replay. A matching reference with a different warehouse, SKU, or quantity returns `409`, rolling back the whole file. Return `400` for invalid rows or unknown warehouse/SKU, `413` for an oversized upload, and `415` for an unsupported media type. Include the source row number for row-level failures where available.
- Reuse the receipt persistence logic in both endpoints. Let the database constraint arbitrate concurrent inserts. In overlapping batches, acquire writes in a consistent source-reference order while retaining original row numbers for error messages.
- Use [receipts-with-duplicate.csv](../samples/receipts-with-duplicate.csv) and [receipts-conflicting.csv](../samples/receipts-conflicting.csv) for the expected outcomes below.

## 3. Record physical counts and open cases

**Endpoint** `POST /counts` accepts `warehouse`, `sku`, `countReference`, and `observedQuantity`. The observed quantity is a non-negative integer. Require a nonblank count reference up to 128 characters and a known warehouse/SKU. Use a unique count reference across this demo.

- Compare the observed quantity to the expected quantity from a PostgreSQL snapshot at submission. Persist both quantities and their timestamp for every accepted count. Compute the expected quantity from one statement snapshot so concurrent receipts cannot produce a mixed read.
- Create an Open case in the same transaction only when the values differ. Persist a unique relationship between the case and count. Recording a count does not create a stock movement.
- Return `201` with `countId`, `expectedQuantity`, `observedQuantity`, and nullable `caseId`. A replay of the same reference and payload returns `200` with the original response fields, even if the stock later changes. A replay with changed input returns `409`. Invalid input returns `400`. Use database uniqueness to handle overlapping requests.
- Provide `GET /cases/{id}` with `caseId`, `countId`, `warehouse`, `sku`, `status`, `expectedQuantity`, and `observedQuantity`. Unknown IDs return `404`.
- Add an incremental SQL migration. Document how to apply it safely to the original database and have the fresh setup apply the migrations in order. Docker's initialization directory runs only on first volume initialization. Keep the data in existing volumes.

## 4. Verify and document the demo

Use a dedicated PostgreSQL test database or isolated Compose project. Use a disposable test volume for destructive test cleanup. Keep the developer database available for manual experiments.

| Scenario | Evidence of completion |
| --- | --- |
| Import the duplicate fixture on a clean database | 3 rows read, 2 inserted, 1 duplicate, and stock 48. |
| Replay the duplicate fixture | 0 inserted, 3 duplicates, and stock stays at 48. |
| Import the conflicting fixture | HTTP 409 and no new ledger rows, including the valid new receipt in the same file. |
| Import invalid input | Invalid CSV or unknown SKU returns 400 and the ledger stays unchanged. |
| Record a count of 36 | One Open case with expected 48 and observed 36. Stock still reads 48. |
| Repeat the count, including simultaneous requests | Same count ID and case ID. Exactly one stored count and case for that reference. |
| Retry the count after a later receipt | The original snapshot is returned. A fresh count sees the new balance. |
| Submit a count equal to recorded stock | Count is persisted and case ID is null. |
| Reuse the count reference with changed quantity | HTTP 409; original count and case remain intact. |
| Run the existing receipt replay checks | A pair of simultaneous identical receipts records one movement and returns the same ID. |

Cover these behaviors with repeatable automated tests or a repeatable local verification script that fails on a mismatch. Test against real PostgreSQL. Documentation should show startup, migration, build and test commands, plus one manual walkthrough using the included fixtures. The demo is local and uses synthetic data. Later work includes agent jobs, approvals, sign-in, supervisor review actions, and deployment.
