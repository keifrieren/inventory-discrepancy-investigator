# Inventory discrepancy investigator

## Architecture

Start with a modular monolith. ASP.NET Core on .NET 10 hosts the HTTP API and hosts the Blazor Web App with Interactive Server and MudBlazor. PostgreSQL is the system of record. Docker Compose provides the local database. Use C#, SQL, Razor, HTML, CSS, YAML, and Bash or PowerShell.

| Module | Responsibility |
| --- | --- |
| Inventory | Own warehouses, SKUs, and the append-only stock ledger. Derive balances from signed movements. Post corrections as new movements. |
| Imports | Validate files, record source row identities, and submit valid movements to Inventory. Repeated source rows with matching normalized values return their original outcome. Different values under the same identity enter review. |
| Discrepancies | Record a physical count and the ledger balance observed at count time. Open a case with the affected warehouse, SKU, and the ledger revision used for comparison. |
| Investigations | Run a durable C# job that chooses typed, read-only evidence queries within the case scope. Record the evidence IDs and propose a correction, recount, or escalation. |
| Approvals | Authenticate supervisors, review proposals, and apply an approved ledger correction. Record who made each decision and when. |

## Workflow

1. Import receipt and shipment rows into the ledger. Deduplicate each row using a stable source identity. Post both sides of a future transfer in one database transaction.
2. Record a physical count and its expected balance in one consistent transaction. A mismatch opens a case and creates an investigation job in that same transaction.
3. A worker claims the job with a renewable lease. The investigator reads case-scoped records through C# tool handlers. The first investigator uses deterministic rules and the same tool contracts as the later model-backed investigator.
4. The investigator records an evidence-backed proposal or escalates to a human. The server validates that cited evidence belongs to the case and that the proposed action is allowed. Bound model calls by timeout and step count. Treat imported notes as data.
5. A supervisor reviews the proposal. In one transaction, serialize against ledger writes for that warehouse and SKU, recheck the revision, append the correction, and record the review and outcome. A unique correction reference prevents duplicate posting. A changed revision sends the case back for review.

## Build order

| Phase | Demonstrate |
| --- | --- |
| Ledger | Submit a receipt twice and see one stock movement. Reusing the source reference with different inputs returns a conflict. |
| Imports and counts | Replay a CSV with a duplicate row, then record a short physical count and see one case opened for that count. Add real PostgreSQL integration tests for concurrent receipts and imports. |
| Investigation | Run the same cases through a rule-based investigator and a model-backed investigator. Inspect evidence trails and recover an interrupted worker. |
| Approvals | Show an approved correction, a rejected stale proposal, and two concurrent approval attempts yielding one correction. Extend the Blazor case detail with supervisor actions. |
| Operations | Add CI, structured logs, health checks, deployment to Linux, and a backup restoration drill. Compare investigator accuracy and escalation behavior on known cases. |

Use VS Code for editing, the integrated terminal for builds, and Docker Compose for local PostgreSQL. Start with one warehouse and one SKU. Keep work in small changes focused on one backend behavior at a time.

## Backend architecture and schema map

The solid path below exists today. Planned modules are shown separately so the diagram
can guide each later implementation without suggesting that it already runs.

```mermaid
flowchart LR
    API[Minimal API] --> Receipt[Receipt writer]
    API --> Import[CSV import]
    Import --> Receipt
    API --> Count[Count service]
    UI[Blazor server] --> Count
    UI --> Query[Inventory queries]
    API --> Query
    Receipt --> DB[(PostgreSQL)]
    Count --> DB
    Query --> DB
    Job[Investigation jobs - planned] -.-> DB
    Investigator[Investigator - planned] -.-> Job
    Investigator -.-> Evidence[Scoped evidence - planned]
    Evidence -.-> DB
    Review[Supervisor review - planned] -.-> DB
```

### Current database

```mermaid
erDiagram
    WAREHOUSES ||--o{ STOCK_MOVEMENTS : contains
    PRODUCTS ||--o{ STOCK_MOVEMENTS : identifies
    WAREHOUSES ||--o{ PHYSICAL_COUNTS : has
    PRODUCTS ||--o{ PHYSICAL_COUNTS : identifies
    PHYSICAL_COUNTS ||--o| DISCREPANCY_CASES : opens
    WAREHOUSES {
        text code PK
    }
    PRODUCTS {
        text sku PK
    }
    STOCK_MOVEMENTS {
        bigint id PK
        text warehouse_code FK
        text sku FK
        text source_reference UK
        integer quantity_delta
        timestamptz recorded_at
    }
    PHYSICAL_COUNTS {
        bigint id PK
        text warehouse_code FK
        text sku FK
        text count_reference UK
        bigint expected_quantity
        integer observed_quantity
        timestamptz recorded_at
    }
    DISCREPANCY_CASES {
        bigint id PK
        bigint count_id FK,UK
        text status
    }
```

Current migration 001 permits positive receipt movements only. A future additive
migration must introduce signed movements before shipments, transfers, or corrections
can be posted. The current count captures a balance in one statement snapshot, but
does not yet store a ledger revision.

### Proposed later relationships

```mermaid
erDiagram
    DISCREPANCY_CASES ||--o{ INVESTIGATION_JOBS : schedules
    INVESTIGATION_JOBS ||--o{ EVIDENCE_RECORDS : gathers
    INVESTIGATION_JOBS ||--o{ PROPOSALS : produces
    PROPOSALS ||--o{ REVIEWS : receives
    REVIEWS o|--o| STOCK_MOVEMENTS : may_create
```

These proposed entities are design placeholders, not migrations. Design each schema
with its phase and validate its constraints against actual transaction flows. Jobs need
lease ownership and recovery. Evidence must remain scoped to its case. An approval
must serialize with stock writes and reject a stale revision in the same transaction as
its correction. Identity and authorization must precede supervisor actions.

### Foundation and sequence

1. Complete receipt, import, and count acceptance checks, including concurrent writes.
2. Design and migrate signed movements and paired transfers without changing existing
   receipt contracts or removing existing data.
3. Add case timelines and durable leased jobs, then scoped investigation evidence.
4. Add identities, revision checks, and approval transactions before correction controls.
5. Add operational delivery and recovery checks after the core workflows.

Apply migrations in order to a fresh database and separately verify upgrades from an
existing development volume. Never reset the developer volume for acceptance tests.
