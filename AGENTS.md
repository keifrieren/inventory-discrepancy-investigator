# Project instructions

- For the first T3 Code build, follow docs/BASIC_REQUIREMENTS.md. ARCHITECTURE.md and docs/ROADMAP.md describe the longer project.
- Author C# for the application and tests, SQL for data, Razor and plain HTML/CSS for the UI, and YAML, Bash or PowerShell for operations. Do not author TypeScript, JavaScript, or Python.
- Keep stock changes in the ledger. Parameterize SQL and exercise duplicate and concurrent writes against PostgreSQL.
- Preserve working API behavior, the existing migration, and existing data. Add migrations and validate both fresh and existing development volumes.
- Keep investigator tools scoped to case evidence. Stock corrections require supervisor authorization and a server-side revision check.
- After each task, update docs/PROGRESS.md with the changed behavior, commands and actual results, one lesson tied to the code, and the next task. Add concise comments where behavior depends on concurrency, transactions, or retries.
