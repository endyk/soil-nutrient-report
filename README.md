# Soil Nutrient Report

Turn grid soil samples into an estimated value of the nutrients in a field: a layered .NET 10 API, a Next.js front end, Azure SQL, a Python MCP server and staged releases to Azure Container Apps.

[![CI](https://github.com/endyk/soil-nutrient-report/actions/workflows/ci.yml/badge.svg)](https://github.com/endyk/soil-nutrient-report/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Next.js](https://img.shields.io/badge/Next.js-16-black)
![Python](https://img.shields.io/badge/Python-3.12-3776AB)
![Azure Container Apps](https://img.shields.io/badge/Azure-Container%20Apps-0078D4)

![The North 80 report: hindcast-adjusted nutrient rows, total, amortization, the checked AI summary and recent reports](docs/screenshot.png)

## What it does

A field is sampled on a grid. Each sample has a GPS point, the acres it represents, a depth and a ppm reading per nutrient. The app converts ppm to pounds per acre, averages the samples by acreage, then adjusts the result back to the acquisition date using the field's history (fertilizer applied, crop removal). Only the **excess over a regional baseline** has value, priced at the regional price in effect on the acquisition date. Nutrients with no excess stay in the report at $0 with the reason.

> All coefficients, baselines and prices are synthetic and illustrative. This is not agronomic, financial or tax advice.

<details>
<summary>Worked example: the seeded "North 80" field (hand-computed in the domain test)</summary>

80 acres, Central Plains, acquired 2023-04-01, sampled 2025-03-10 at 6.75 in. Eight 10-acre grid cells, a 2023 corn year and a 2024 soybean year.

| Nutrient | Current lb/ac | Hindcast adj. | At acquisition | Baseline | Excess lb/ac | Excess lb | $/lb (2022-01-01) | Value |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Nitrogen (N) | 72 | +160 | 232 | 250 | 0 | 0 | 0.70 | $0.00 (no excess over baseline) |
| Phosphorus (P) | 90 | +18 | 108 | 80 | 28 | 2,240 | 0.85 | $1,904.00 |
| Potassium (K) | 360 | +34 | 394 | 300 | 94 | 7,520 | 0.60 | $4,512.00 |
| Sulfur (S) | 27 | +6 | 33 | 40 | 0 | 0 | 0.30 | $0.00 (no excess over baseline) |
| Zinc (Zn) | 4.5 | -0.05 | 4.45 | 4.0 | 0.45 | 36 | 1.50 | $54.00 |
| **Total** | | | | | | | | **$6,470.00** |

Straight-line over 4 years: $1,617.50 a year. The same figures come out of the browser, `GET /reports/{id}` and the MCP tools.

</details>

## Highlights

- **Layered and small.** Domain (pure maths, no packages), Application (use cases, validation, ports), Infrastructure (EF Core), Api (wiring). Dependencies point inward.
- **Tests first.** Every domain rule has a test written before the code, including a hand-computed field; the same numbers are checked end to end in a real browser.
- **EF Core migrations.** A checked-in initial migration, applied by a one-shot migrator locally and by a migration bundle in the deploy workflow. The API never migrates on startup.
- **MCP server.** A Python server exposes the API as four tools for Claude Code or any MCP client.
- **Staged, zero-downtime releases.** Build once, dev first, then production behind a reviewer approval; new revisions take 0% traffic until healthy.
- **AI explanation with a number check.** The model explains, it never calculates: every figure in the summary is checked against the report and a summary that states any other number is rejected.
- **AI-assisted SDLC.** A documented loop, project conventions and a skill in `.claude/`, and an AI review on every PR that never approves.

## Architecture

```mermaid
flowchart LR
    B[Browser] -->|HTTPS| W["web<br/>Next.js route handlers"]
    W -->|"internal ingress"| A["api<br/>.NET 10 minimal API"]
    A -->|EF Core| S[("Azure SQL<br/>serverless")]
    M["mcp<br/>Python MCP server"] -->|HTTP| A
    A -->|"explain only"| C[Claude API]
    KV["Key Vault<br/>SQL connection and Anthropic key secrets"] -.->|secret reference<br/>managed identity| A
    A -.->|OpenTelemetry| AI[Application Insights]
```

Request flow (saving a report):

1. The browser posts the field form to a Next.js route handler (`/api/reports`). The browser never sees the API's address.
2. The handler validates the shape of the body and calls the API (`POST /reports`) using `API_BASE_URL`.
3. The API validates the request against the reference data (known region, a price in effect on the acquisition date, grid acres adding up to the field, GPS ranges) and returns RFC 7807 field errors if anything is wrong.
4. `NutrientValueCalculator` computes the report from the grid samples and history.
5. `EfReportRepository` stores the field, the report and one line per nutrient in Azure SQL; the API answers `201` with the saved report.
6. The page shows the report and refreshes Recent reports. The MCP server calls the same endpoints.

### AI explanation

`POST /api/reports/explain` takes the same body as `POST /api/reports` and returns `{ report, summary, model }`. The API recomputes the report itself (it never trusts client numbers), sends the computed fields (never the field name or any other typed text) to `claude-haiku-5-5` with the system prompt in [report-explainer-system-prompt.md](api/src/SoilReport.Infrastructure/report-explainer-system-prompt.md), and runs `SummaryNumberCheck` on the answer: every number in the summary (dollars, pounds, acres, percentages, years) must appear in that input as a computed number or date part, with the same value after formatting (`$4,800` equals `4800.00`). A rounded figure the report does not show is rejected.

| Status | Meaning |
|---|---|
| `200` | Checked summary |
| `400` | Invalid request (same field errors as calculate) |
| `429` | `Too many summary requests, try again in a minute` (one global budget for the route, fixed window, `RateLimit:ExplainBudget` in appsettings) |
| `502` | `summary failed number check: <number>`; the summary is discarded |
| `503` | `AI summary is not configured: set ANTHROPIC_API_KEY` |

The key is read from `Anthropic:ApiKey` or the `ANTHROPIC_API_KEY` environment variable (compose passes the host's through; Azure injects it from Key Vault secret `anthropic-api-key`). Without it everything else runs. The web button appears after Calculate or Save; a report reopened from Recent reports keeps only its computed lines, so it cannot be re-explained.

## Tech stack

| Layer | Technology | Why |
|---|---|---|
| API | .NET 10 minimal API, C# | One-line endpoints that call testable use cases; OpenAPI built in |
| Persistence | EF Core 10, SQL Server provider, Azure SQL serverless | Explicit schema and migrations; serverless pauses when idle |
| Web | Next.js 16 App Router, TypeScript (strict), Tailwind | Server route handlers keep the API internal; typed boundary parsing |
| MCP | Python 3.12, official `mcp` SDK, Pydantic, httpx | Typed models that mirror the API contract |
| Tests | xUnit, Vitest, pytest + respx, real SQL Server for integration | Each layer is tested where its risk is |
| Infra | Bicep, Container Apps, Key Vault, ACR | Native Azure, no state file to manage |
| Delivery | GitHub Actions, OIDC, GitHub environments | No stored cloud credential; production needs an approval |
| Observability | OpenTelemetry to Application Insights | Opt-in, off for local runs and tests |

## Quick start

```bash
docker compose up --build
```

Open <http://localhost:3000>, choose **Load North 80 sample**, **Calculate report**, then **Save report**. The saved report appears under Recent reports. The API is at <http://localhost:8081> (`/health`, `/openapi/v1.json`).

Optional: to try **Explain this report**, start with your own key: `ANTHROPIC_API_KEY=<your-key> docker compose up --build`. Without a key, everything else works and the button says how to enable it.

<details>
<summary>Per-project development commands</summary>

The .NET SDK is not assumed to be installed; every `dotnet` command below can run in `mcr.microsoft.com/dotnet/sdk:10.0`.

```bash
# API (SQL Server needed: docker compose up -d sql migrate)
cd api
export ConnectionStrings__SoilReport='Server=localhost,1433;Database=SoilReport;User Id=sa;Password=Dev-only-Passw0rd!;TrustServerCertificate=True;Encrypt=False'
dotnet run --project src/SoilReport.Api            # http://localhost:5163 by default

# Apply migrations by hand (the same command the migrator service runs)
dotnet tool restore
dotnet ef database update --project src/SoilReport.Infrastructure --startup-project src/SoilReport.Infrastructure --connection "$ConnectionStrings__SoilReport"

# Web (Node 22)
cd web && npm ci && API_BASE_URL=http://localhost:8081 npm run dev

# MCP server (Python 3.12; uv or venv + pip)
cd mcp && uv venv && uv pip install -e '.[dev]'
SOIL_REPORT_API_URL=http://localhost:8081 .venv/bin/python -m soil_report_mcp.server
```

`azure-sql-edge` is the default SQL image in `docker-compose.yml` because it is multi-arch (it runs on ARM laptops). On x64 you can run `SQL_IMAGE=mcr.microsoft.com/mssql/server:2022-latest docker compose up --build`.

</details>

## Testing

| Layer | What is tested | Command |
|---|---|---|
| Domain | Weighted average, depth factor, excess floor at zero, price-date lookup (and the no-price error), hindcast math and the history-missing flag, amortization, the North 80 field | `cd api && dotnet test --filter "Category!=Integration&Category!=Live"` |
| Application | Validation rules (GPS ranges, grid acres vs field acres, history), use cases against a fake repository | same |
| API | Endpoints through `WebApplicationFactory`: calculate, validation problems, rounding at the edge, health, OpenAPI | same |
| Integration | The real API on a real SQL Server with the checked-in migration: saved report equals the calculated one, newest-first list, 404, rejected input stores nothing | see below |
| Explain | The number check (faithful summary, invented number named, formatting-only differences, rounding the report does not show) and the endpoint with a fake explainer at the boundary (200, 502, 503, 400) | same |
| Live (opt-in) | The real model summarises North 80 and passes the number check; excluded from CI and the commands above | see below |
| Web | Boundary parsers against responses captured from the running API, form state, API client | `cd web && npm run lint && npm run typecheck && npm test && npm run build` |
| MCP | Tool calls with the HTTP layer mocked (respx), error mapping | `cd mcp && .venv/bin/ruff check . && .venv/bin/ruff format --check . && .venv/bin/pytest` |

Integration tests need a SQL Server and fail loudly without one (`TEST_SQL_CONNECTION`). CI uses a service container; locally:

```bash
docker network create soil-test
docker run -d --name soil-sql --network soil-test -e ACCEPT_EULA=Y -e 'MSSQL_SA_PASSWORD=Dev-only-Passw0rd!' mcr.microsoft.com/azure-sql-edge:latest
docker run --rm --network soil-test -v "$PWD":/repo -w /repo/api \
  -e 'TEST_SQL_CONNECTION=Server=soil-sql,1433;User Id=sa;Password=Dev-only-Passw0rd!;TrustServerCertificate=True;Encrypt=False' \
  mcr.microsoft.com/dotnet/sdk:10.0 dotnet test --filter "Category!=Live"
```

The live test calls the real model, so it needs a key and costs a little:

```bash
export ANTHROPIC_API_KEY=...   # your own key, never committed
docker run --rm -e ANTHROPIC_API_KEY -v "$PWD":/repo -w /repo/api mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet test --filter "Category=Live" --logger "console;verbosity=detailed"
```

## Deployment

[deploy-azure.yml](.github/workflows/deploy-azure.yml) is manual and runs only on `main`:

1. **Build once**: both images and the EF Core migration bundle are built for the commit and stored as one artifact.
2. **dev** (`environment: dev`): Bicep pass 1 (registry, Key Vault, Azure SQL, environment), push the same images, apply migrations, deploy new revisions at 0% traffic, wait for them to report Healthy, shift 100% traffic, deactivate the old revisions, smoke-test the public URL (which renders from the API, so it exercises web, API and SQL).
3. **production** (`environment: production`): the same job, started only after a required reviewer approves the environment.

Every deploy job has `if: github.ref == 'refs/heads/main'`. There is no free-text resource-group input: each environment's resource group comes from `infra/main.parameters.dev.json` or `infra/main.parameters.production.json`. Status: the Bicep compiles with `az bicep build` and the workflows pass `actionlint`; nothing has been deployed to a real subscription yet.

<details>
<summary>One-time setup: OIDC, Key Vault, Azure SQL, GitHub environments</summary>

**For each environment (dev and production), in its own resource group:**

1. Create an Entra app registration (the deploy principal) with a federated credential per environment (issuer `https://token.actions.githubusercontent.com`, audience `api://AzureADTokenExchange`):
   - subject `repo:endyk/soil-nutrient-report:environment:dev`
   - subject `repo:endyk/soil-nutrient-report:environment:production`
2. Give the principal roles on **its own resource group only**, never the subscription: `Contributor` and `User Access Administrator` (the Bicep creates role assignments). The Bicep grants it `AcrPush` on the registry.
3. Create an Entra group for SQL admins and add the deploy principal and yourself. Put the group's name and object id in the parameter file (`sqlEntraAdminLogin`, `sqlEntraAdminObjectId`) and the principal's object id in `deployerPrincipalId`.
4. In GitHub, create the environments `dev` and `production`. On `production`, add **required reviewers** and restrict deployment branches to `main`. Add `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` and `AZURE_SUBSCRIPTION_ID` as environment secrets in each.
5. Run the deploy once. After pass 1 creates the database, connect as a member of the SQL admin group and let the API's managed identity in (its name is the `appIdentityName` output of the deployment):

   ```sql
   CREATE USER [soilreport-app-<suffix>] FROM EXTERNAL PROVIDER;
   ALTER ROLE db_datareader ADD MEMBER [soilreport-app-<suffix>];
   ALTER ROLE db_datawriter ADD MEMBER [soilreport-app-<suffix>];
   ```

   Then run the workflow again.

**Secrets.** Azure SQL is Entra-only (SQL logins disabled), so no database password exists. The connection string (`Authentication=Active Directory Managed Identity`, no password) is stored as the Key Vault secret `sql-connection`. The API container app references it as a Key Vault secret reference resolved by its user-assigned identity, which holds `Key Vault Secrets User` on the vault (RBAC mode). The API reads it as `ConnectionStrings__SoilReport`.

**Migrations.** The workflow opens a temporary SQL firewall rule for the runner's IP, runs the EF Core bundle as the deploy principal, and always removes the rule. Write migrations to be backward compatible (add first, remove in a later release): the previous revision keeps serving until the new one is healthy.

**Zero downtime.** Both apps use `activeRevisionsMode: Multiple`. A deploy creates a revision named `<app>--r<sha7><run>` at 0% traffic, the workflow waits for its probes to report Healthy, moves 100% of traffic, then deactivates the old revision. A revision that never becomes healthy is deactivated; users never reached it. The API keeps at least one replica so a 0% revision is actually running.

</details>

**Rollback.** Reactivate the previous revision, send it all traffic, deactivate the bad one:

```bash
az containerapp revision list -g <resource-group> -n soilreport-api -o table   # find the previous revision
infra/scripts/rollback.sh <resource-group> soilreport-api <previous-revision>
infra/scripts/rollback.sh <resource-group> soilreport-web <previous-revision>
```

## AI-assisted engineering

- **A written loop.** Plan, test first, small generated commits, a human reviews every change before merge, with an independent AI validator on every round, CI gates, then an AI second reader. Details and known limits: [AI-SDLC.md](AI-SDLC.md).
- **Conventions in the repo.** [.claude/CLAUDE.md](.claude/CLAUDE.md) holds the rules every session starts from (layering, no `any`, no fallbacks, derive rather than store). A skill walks through adding a nutrient end to end ([.claude/skills/add-nutrient](.claude/skills/add-nutrient/SKILL.md)), and a hook blocks edits to `.env` files.
- **AI in the product, with a guard.** The report explanation is written by Claude but never calculates: a pure number check rejects any summary that states a figure the report does not contain ([SummaryNumberCheck](api/src/SoilReport.Application/SummaryNumberCheck.cs)).
- **AI review on PRs.** [claude-review.yml](.github/workflows/claude-review.yml) reads the diff against those conventions and comments. It never approves or merges.
- **An MCP server.** [mcp/](mcp/README.md) lets an assistant calculate, save and look up reports through the same API the web app uses.

### Use it from Claude Code

The repo's [.mcp.json](.mcp.json) registers the server. Start the stack (`docker compose up --build`), create the server's environment once (`cd mcp && uv venv && uv pip install -e '.[dev]'`), open the repo in Claude Code and approve the `soil-report` server. Then try:

> Calculate a soil report for a 40-acre field in the Delta region, acquired 2024-05-01 and sampled 2025-02-01, with four 10-acre grid cells at 6.75 in (N 30, P 40, K 150, S 12, Zn 2.0 ppm in each). Show the per-nutrient excess and total, then save it and list recent reports.

The four tools are `calculate_report`, `save_report`, `list_reports` and `get_report`; errors from the API (for example an unknown region) come back as tool errors with the API's field messages.

## Design decisions and trade-offs

| Decision | Chosen | Alternative | Why |
|---|---|---|---|
| Nutrients | Data in `reference-data.json` (code and name) | An enum per nutrient | Adding one is a data change; the form and report follow the config |
| Stored vs derived | Store computed lines; derive the total and amortization on read | Store totals and schedules too | One source of truth; nothing to keep in sync |
| What a report keeps | The computed report, not the raw samples and history | Persist every input | Smaller schema, enough to re-read a result; raw inputs are a roadmap item |
| Migrations | Applied by a bundle or one-shot job | Auto-migrate on startup | A new revision must not race or run DDL at 0% traffic |
| Database auth | Managed identity, Entra-only SQL, Key Vault reference | SQL login with a password secret | No password to leak or rotate |
| Web to API | Server route handlers over internal ingress | Browser calls the API (CORS) | The API stays off the internet |
| Releases | `Multiple` revisions, shift traffic after health | Single revision, rolling replace | Rollback is one command and users never see a bad revision |
| Rounding | At the response edge only | In the calculator | Full precision inside; one place that decides cents |
| SQL network | Public endpoint, Entra-only auth, Azure-services rule | VNet + private endpoint, public access off | Keeps the sample deployable on a Consumption environment; the production path is the private endpoint with migrations run as a Container Apps job inside the VNet |
| AI summary | The model writes, a pure check verifies every number | Let the model calculate, or trust its text | Money figures come only from the calculator; an invented number fails loudly instead of reaching the page |
| Explain route | A global budget cap (5 a minute, configurable); the model sees computed fields only | No limit; send the whole report | Each call is a paid model call and the route is unauthenticated. The cap protects the spend; per-user limits belong at the public edge (gateway or front door) together with sign-in |
| Local SQL | azure-sql-edge (multi-arch) | SQL Server 2022 image | Runs on ARM laptops; CI uses SQL Server 2022 on x64 |

## Project structure

```
api/                        .NET solution
  src/SoilReport.Domain         calculator, reference data types
  src/SoilReport.Application    use cases, validation, ports
  src/SoilReport.Infrastructure EF Core model, repository, migrations
  src/SoilReport.Api            endpoints, reference-data.json, sample-fields/
  tests/SoilReport.Tests        unit, API and SQL integration tests
web/                        Next.js app (src/app, src/components, src/lib)
mcp/                        Python MCP server and tests
infra/                      main.bicep, per-environment parameters, rollout scripts
.github/workflows/          ci, deploy-azure (+ deploy-environment), claude-review
.claude/                    CLAUDE.md, add-nutrient skill, secret-file hook
docker-compose.yml          sql, migrate, api, web
```

## Roadmap and out of scope

- Persist the raw grid samples and history with each report, and add report export (PDF/CSV).
- Ranchland adjustments (stocking rates), more regions and a real price source.
- Authentication, per-user reports and a field catalogue.
- Browser end-to-end tests in CI (the outcome is checked in a headless browser by hand today).
- A custom domain and a WAF.
- Private networking: a private endpoint for Azure SQL (public access off) and for Key Vault, with migrations run as a Container Apps job inside the VNet, replacing the Azure-services firewall rule.

## License

[MIT](LICENSE)
