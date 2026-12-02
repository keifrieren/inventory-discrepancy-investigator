# A 20-week build and study plan

Plan for roughly six to eight hours a week. Move to the next phase when you can demonstrate the exit check and explain the data flow yourself. T3 Code should implement the first delivery from [Basic Requirements](BASIC_REQUIREMENTS.md). Use a separate thread or prompt for each later phase.

| Weeks | Build | Learn | Exit check |
| --- | --- | --- | --- |
| 1–3 | Start the API and PostgreSQL. Import receipt CSVs. Record physical counts and open cases. | HTTP contracts, parameterized SQL, constraints, idempotency, migrations, and transactions. | Import the same file twice, read stock of 48, record 36, and retrieve one Open case. |
| 4–7 | Add shipments, paired transfers, case timelines, and durable investigation jobs. | Signed movements, atomic writes, job leasing, retry backoff, and state machines. | A failed transfer leaves both balances intact. An interrupted worker allows its job to be recovered. |
| 8–11 | Build a rule-based investigator using typed evidence queries. Add a model-backed investigator through the same tool interface. Create a labeled set of cases. | Scoped tool calls, structured output, timeouts, replay, and agent evaluation. | The agent adapts its next lookup to the evidence and returns either traceable records or a reason to escalate. Compare it with the rule-based baseline. |
| 12–15 | Add operator and supervisor accounts, approval transactions, audit history, and supervisor controls on the Blazor case detail. | Resource authorization, stale data detection, concurrency, Blazor components, and accessibility. | A stale proposal returns to review. Two concurrent approvals for one correction produce one ledger movement. |
| 16–20 | Set up CI, container builds, Linux deployment, tracing, load tests, and backup restoration. | Delivery pipelines, migration execution, signals, secrets, and recovery drills. | Deploy a version, trace an investigation from request to job, and restore the database into a fresh environment. |

## A repeatable development workflow

1. Describe one observable behavior and write down its edge cases. Example: “Retrying a count returns the original snapshot after stock changes.”
2. Read the relevant workbook note and sketch the SQL or state change yourself. Predict the result when two clients submit at once.
3. Ask T3 Code to implement that slice. Review the diff from the HTTP endpoint down to the transaction.
4. Run the happy path and one failure case. Check stored rows as well as the HTTP response.
5. Update [Progress](PROGRESS.md). If using Git, review the diff before committing one working slice.

## Workbook

- [Ledger and SQL](workbook/01-ledger-and-sql.md)
- [CSV imports, physical counts, and cases](workbook/02-imports-and-counts.md)
- [Background jobs and the AI investigator](workbook/03-jobs-and-agent.md)
- [Approvals and the supervisor UI](workbook/04-approvals-and-ui.md)
- [Deployment and recovery](workbook/05-deployment-and-recovery.md)
- [Tools and primary references](RESOURCES.md)
