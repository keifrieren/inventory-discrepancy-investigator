# Start the Inventory Investigator in T3 Code

This folder extends the original receipt API starter with a Blazor stock desk, physical counts, and case review. The immediate build is a local demo in which a CSV import results in a verified stock balance, a physical count creates a discrepancy, and an operator can retrieve the case over HTTP.

## Setup on Windows or WSL

1. Extract the ZIP and open the inner `InventoryInvestigator` folder in T3 Code. This is the folder that contains `AGENTS.md` and `compose.yaml`. You can also open the same folder in VS Code for reading and debugging.
2. Make sure your Codex provider is connected in T3 Code. Start Docker Desktop or your Docker engine and check that the .NET 10 SDK is available in the shell where T3 Code runs commands. If you use WSL, check that both `dotnet` and `docker` work inside that distribution.
3. In a terminal opened at the project root, check `dotnet --list-sdks`, `docker version`, and `docker compose version`. Follow [README.md](README.md) for the existing receipt demo and [Resources](docs/RESOURCES.md) for setup links. A model API key is optional for later phases.
4. Start a T3 Code thread in that folder and paste the text below. Read the workbook note for each phase while it runs.

## Paste into T3 Code

> Read AGENTS.md, ARCHITECTURE.md, docs/BASIC_REQUIREMENTS.md, and the relevant workbook notes. Confirm the working directory and inspect the existing code. Verify the implemented receipt, count, and case behavior, then finish the outstanding CSV import and verification tasks in Basic Requirements, including implementing and running real PostgreSQL acceptance tests. Preserve the existing receipt API and data. Author only C#, SQL, Razor/HTML/CSS, YAML, or PowerShell/Bash as appropriate. Enforce the exact fixture outcomes and API contracts. Keep code straightforward and add short comments for concurrency, transaction, idempotency, and snapshot decisions. After each task, update docs/PROGRESS.md with what changed, commands and observed results, one learning takeaway, and the next task. If you cannot run a check, record the specific blocker and finish independent work. Stop after completing the Basic Requirements. Report build and test evidence and the exact commands I can use to demonstrate the result. Keep the project local.

## Reading order

1. [Architecture](ARCHITECTURE.md) for component ownership.
2. [Basic requirements](docs/BASIC_REQUIREMENTS.md) for what T3 Code should finish in this run.
3. [Workbook](docs/workbook/01-ledger-and-sql.md) for what to observe in the existing starter.
4. [Roadmap](docs/ROADMAP.md) for the remaining months.
