# Frontend architecture

Use a stock desk for daily work. Put the current ledger quantity and count form before the discrepancy queue so an operator can complete the main task without navigating. Use a separate case URL for investigation and review. Show numbers and status labels together so color is never the only source of meaning.

```mermaid
flowchart TD
    UI["Blazor Interactive Server"] --> USE["C# use cases"]
    HTTP["ASP.NET Core API"] --> USE
    USE --> PG["Npgsql and PostgreSQL"]
    USE --> JOB["Investigation worker (planned)"]
    JOB --> PG
```

| Route | Purpose | Status |
| --- | --- | --- |
| `/` | Show stock, record a count, and list up to 100 discrepancies sorted by absolute variance | Implemented for the seeded SKU |
| `/review/cases/{id}` | Show status, recorded time, expected and counted quantities, and variance from the saved snapshot | Implemented |
| `/cases/{id}` | Expose the same case data as JSON for scripts and tests | Implemented |
| Case approval controls | Show agent evidence and let authorized supervisors approve, reject, or request a recount | Planned |

## Follow one form submission

1. Start at `Components/Pages/Dashboard.razor`. Blazor sends the form event to its server circuit. The component calls `Discrepancies.RecordAsync`.
2. Compare `DiscrepancyEndpoints.cs`. The HTTP endpoint calls the same method and maps the result to a status code.
3. In `Discrepancies.cs`, read the ledger total from one statement snapshot and record the count. A mismatch creates the case in the same transaction. A repeated reference returns the stored snapshot.
4. Follow the returned case ID to `Components/Pages/ReviewCase.razor`. The page reads that snapshot. A delivery posted later can change the stock desk balance while the case continues to show the original comparison.

The server owns database credentials and domain decisions. Components call C# services directly in the same process. MudBlazor is used for theme, panels, buttons, and alerts. Semantic HTML and shared CSS keep the first screen small and keyboard friendly. Blazor and MudBlazor provide runtime browser scripts, and the project authors C#, Razor, CSS, and SQL.

When the review workflow gains identities, enforce authorization inside the case use cases so API and Blazor requests face the same checks. Add filtering and pagination when the case queue needs more than its first 100 records. The current demo uses localhost and synthetic data.
