# Soil Nutrient Report

Turn a field's grid soil samples into an estimated value of the nutrients in the soil. Synthetic data, illustrative only.

## Stack

- `api/`: .NET 10 minimal API. Projects: `SoilReport.Domain` (calculation and reference-data types, no framework deps), `SoilReport.Application` (use cases, validation, ports), `SoilReport.Infrastructure` (EF Core, SQL Server, migrations), `SoilReport.Api` (endpoints, DI, config, telemetry). xUnit tests in `api/tests/SoilReport.Tests`.
- `web/`: Next.js App Router, TypeScript strict, Tailwind, Vitest. The browser talks to route handlers under `/api/*`; they call the API using `API_BASE_URL`.
- `mcp/`: Python MCP server (official SDK) that exposes the API as four tools. pytest + ruff.
- `infra/`: Bicep (Container Apps, Key Vault, Azure SQL). `.github/workflows/`: CI, staged deploy, Claude PR review.

## Commands

dotnet is not assumed to be installed locally; run it in Docker if needed.

```bash
# API tests without a database (CI and the README run the integration tests too, against SQL Server)
docker run --rm -v "$PWD":/repo -w /repo/api mcr.microsoft.com/dotnet/sdk:10.0 dotnet test --filter "Category!=Integration&Category!=Live"
# Web gates (from web/)
npm run lint && npm run typecheck && npm test && npm run build
# MCP gates (from mcp/, after `uv venv && uv pip install -e '.[dev]'`)
.venv/bin/ruff check . && .venv/bin/ruff format --check . && .venv/bin/pytest
# Whole stack
docker compose up --build
```

## Conventions

- Tests first. Write a failing test, make it pass with the least code, repeat. Behaviour changes without a test are not done.
- The nutrient maths lives only in `NutrientValueCalculator` (Domain). Nothing else multiplies ppm by anything.
- Layering points inward: Api -> Application -> Domain; Infrastructure implements Application ports. Domain references no packages.
- Derive, do not store: a saved report keeps the computed lines; the total is the sum of the lines and the amortization schedule is recomputed on read.
- Money is rounded to cents (and pounds to 4 places) only when building the API response, never inside the calculation.
- No fallbacks. Missing config, prices, crops or readings throw; bad input returns RFC 7807 ProblemDetails with field errors keyed by JSON path (`samples[0].ppm.N`).
- TypeScript: never use `any`. Type API responses from a real captured response (`web/src/lib/__fixtures__`) and validate them at the boundary (`readers.ts`).
- Reference data (nutrients, regional baselines, dated prices, crop removal) is `api/src/SoilReport.Api/reference-data.json` behind `IReferenceDataProvider`. Keep it synthetic.
- The API never applies migrations at startup. Migrations are applied by the compose migrator service locally and by the EF bundle in the deploy workflow.
- The AI explainer only explains. Every number in its summary must pass `SummaryNumberCheck` against the report; never let the model calculate, and never loosen the check to make a summary pass.
- No secrets in the repo. `.env*` files are blocked by a hook; configuration goes through appsettings, Key Vault or workflow secrets. The compose SQL password is a labelled dev-only throwaway.
- Do not name real companies or clients anywhere in code, docs or fixtures.

## Skills

- `.claude/skills/add-nutrient/SKILL.md`: add a new nutrient end to end.
