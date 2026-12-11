# Soil Nutrient Report

Enter one field's soil test (N, P, K in ppm) and get an estimated value of the residual nutrients. Synthetic prices, illustrative only.

## Stack

- `api/`: .NET 10 minimal API. Projects: `SoilReport.Domain` (calculation, no framework deps), `SoilReport.Application` (use case, validation, interfaces), `SoilReport.Api` (endpoints, DI, config, telemetry). xUnit tests in `api/tests/SoilReport.Tests`.
- `web/`: Next.js App Router, TypeScript strict, Tailwind, Vitest. The browser posts to `/api/report`; that route handler calls the API using `API_BASE_URL`.
- `infra/`: Bicep for Azure Container Apps. `.github/workflows/`: CI, manual deploy, Claude PR review.

## Commands

dotnet is not assumed to be installed locally; run it in Docker if needed.

```bash
# API tests
docker run --rm -v "$PWD/api":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet test
# Web gates (from web/)
npm run lint && npm run typecheck && npm test && npm run build
# Whole stack
docker compose up --build
```

## Conventions

- Tests first. Write a failing test, make it pass with the least code, repeat. Behaviour changes without a test are not done.
- The nutrient maths lives only in `NutrientValueCalculator` (Domain). Nothing else multiplies ppm by anything.
- Layering points inward: Api -> Application -> Domain. Domain references no packages.
- Money is rounded to cents only when building the API response, never inside the calculation.
- No fallbacks. Missing config, prices, or readings throw; bad input returns RFC 7807 ProblemDetails with field errors.
- TypeScript: never use `any`. Type API responses from a real captured response and validate them at the boundary.
- Prices come from `api/src/SoilReport.Api/prices.json` through `INutrientPriceProvider`. Keep them synthetic.
- No secrets in the repo. `.env*` files are blocked by a hook; configuration goes through appsettings or workflow secrets.
- Do not name real companies or clients anywhere in code, docs or fixtures.

## Skills

- `.claude/skills/add-nutrient/SKILL.md`: add a new nutrient end to end.
