# Tools and resources

## Install for the first delivery

| Tool | Use | Setup |
| --- | --- | --- |
| T3 Code with the Codex provider connected | Open the local folder and run the handoff | [T3 Code installation](https://github.com/pingdotgg/t3code/blob/main/docs/user/install.md) |
| .NET 10 SDK | Compile, run, and test the C# project | [.NET download](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) |
| Docker with Compose | Run PostgreSQL 17 locally | [Docker Desktop](https://docs.docker.com/desktop/) |
| VS Code and C# tooling | Read code, set breakpoints, and step through requests | [VS Code C# guide](https://code.visualstudio.com/docs/languages/csharp) |
| Git | Review diffs and checkpoint the project | [Git installation](https://git-scm.com/install/) |

The local Compose service supplies PostgreSQL. Use `docker compose exec postgres psql -U inventory -d inventory` if you want an interactive SQL prompt. PowerShell and curl are sufficient for HTTP checks. The sample data is included. The first delivery needs zero model calls.

## Read just before each feature

| When | Read | Apply it to this repo |
| --- | --- | --- |
| Receipt and count endpoints | [ASP.NET Core Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/overview?view=aspnetcore-10.0) and [Npgsql basic usage](https://www.npgsql.org/doc/basic-usage.html) | Trace request binding, query parameters, and async connections. |
| Duplicate imports and snapshots | [PostgreSQL constraints](https://www.postgresql.org/docs/17/ddl-constraints.html), [INSERT](https://www.postgresql.org/docs/17/sql-insert.html), and [transaction isolation](https://www.postgresql.org/docs/17/transaction-iso.html) | Find the constraint that owns deduplication and identify the snapshot used by a count. |
| API integration tests | [ASP.NET Core integration testing](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0) | Drive real requests and use a disposable PostgreSQL database for persistence checks. |
| Worker and investigator | [Hosted services](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services?view=aspnetcore-10.0) and [OpenAI function calling](https://developers.openai.com/api/docs/guides/function-calling) | Recover a leased database job, then connect a model to the existing typed tools. |
| Review screen and permissions | [Blazor render modes](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes?view=aspnetcore-10.0) and [MudBlazor setup](https://mudblazor.com/getting-started/installation) and [OWASP API Security](https://owasp.org/API-Security/) | Render case and evidence details, and verify that only an authorized supervisor can approve. |
| CI and operations | [Compose startup order](https://docs.docker.com/compose/how-tos/startup-order/), [GitHub Actions secure use](https://docs.github.com/en/actions/reference/security/secure-use), and [PostgreSQL backup and restore](https://www.postgresql.org/docs/17/backup.html) | Check readiness, constrain workflow permissions, and restore a test backup. |

If your Codex environment has local skills installed, use the ASP.NET Core skill for HTTP and hosting, PostgreSQL guidance for transactions, and Docker Compose guidance for local services. The project builds with the listed tools alone.
