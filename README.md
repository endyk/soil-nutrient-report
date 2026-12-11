# Soil Nutrient Report

Enter one field's soil test results (nitrogen, phosphorus, potassium in ppm) and get an estimate of what the nutrients still in the soil are worth. It is a small, finished full-stack sample: a Next.js front end, a layered .NET 10 API, tests, Docker, CI, and an Azure Container Apps deployment, built with a documented AI-assisted workflow ([AI-SDLC.md](AI-SDLC.md)).

Live demo: (added after deploy)

> Illustrative calculation with synthetic prices. Not agronomic, financial or tax advice.

![Report screenshot](docs/screenshot.png)

## How the estimate works

For each nutrient: `lb/acre = ppm x (sample depth in / 6) x 2`, because a 6-inch acre slice of soil weighs about 2,000,000 lb, so 1 ppm is about 2 lb/acre. Then `total lb = lb/acre x acres` and `value = total lb x price per lb`. Prices come from a JSON file ([prices.json](api/src/SoilReport.Api/prices.json)). Example: N=20, P=30, K=150 ppm, 6 in, 100 acres gives 40/60/300 lb/acre, 4,000/6,000/30,000 lb, and $20,700.00 in total at the sample prices.

## Architecture

```mermaid
flowchart LR
    B[Browser] -->|form POST /api/report| W["web<br/>Next.js route handler"]
    W -->|"POST /api/reports (API_BASE_URL)"| A["api<br/>.NET 10 minimal API"]
    A --> App[SoilReport.Application<br/>validation + use case]
    App --> D[SoilReport.Domain<br/>NutrientValueCalculator]
    App -. INutrientPriceProvider .-> P[(prices.json)]
    A -. only if connection string set .-> AI[Application Insights]
```

- `SoilReport.Domain`: entities and the calculator. Pure, no packages, no rounding.
- `SoilReport.Application`: the use case, request validation, and the `INutrientPriceProvider` interface.
- `SoilReport.Api`: HTTP endpoints, DI wiring, the JSON price provider, ProblemDetails mapping, `/health`, OpenAPI at `/openapi/v1.json`, CORS from config, OpenTelemetry to Application Insights when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set.
- `web`: one form page and a report view with loading, error and empty states. The browser talks only to the Next.js server, which calls the API; so the API can stay internal in Azure.

## Run it

```bash
docker compose up --build
# web: http://localhost:3000   api: http://localhost:8081 (health at /health)
```

Per project, without Docker Compose:

```bash
# API (needs the .NET 10 SDK, or run via the dotnet SDK Docker image)
cd api && dotnet run --project src/SoilReport.Api
# Web (Node 22)
cd web && npm ci && API_BASE_URL=http://localhost:5000 npm run dev
```

Try the API directly:

```bash
curl -s localhost:8081/api/reports -H 'content-type: application/json' \
  -d '{"fieldName":"North 40","acres":100,"sampleDepthInches":6,"nitrogen":20,"phosphorus":30,"potassium":150}'
```

Bad input (`"acres": 0`, negative ppm) returns `400 application/problem+json` with an `errors` object keyed by field, and the form shows those messages next to the inputs.

## Test

```bash
# API: domain calculation, validation, price provider, and endpoint tests (WebApplicationFactory)
docker run --rm -v "$PWD/api":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet test   # or: cd api && dotnet test
# Web: lint, typecheck, unit tests, production build
cd web && npm run lint && npm run typecheck && npm test && npm run build
```

CI ([ci.yml](.github/workflows/ci.yml)) runs the same gates on every PR and push to `main`, and builds both Docker images without pushing. [claude-review.yml](.github/workflows/claude-review.yml) adds an AI review as a second reader on PRs (needs the `ANTHROPIC_API_KEY` secret); it never approves.

## Deploy to Azure Container Apps

[deploy-azure.yml](.github/workflows/deploy-azure.yml) is manual (`workflow_dispatch`). It signs in with OIDC, so no credential is stored in GitHub, then deploys [infra/main.bicep](infra/main.bicep) in two passes: first the registry, Log Analytics, Application Insights and Container Apps environment; then, after `az acr build` pushes the images tagged with the commit sha, the two container apps. The web app is the only public endpoint; the API has internal ingress and pulls images with a managed identity (AcrPull), not admin credentials.

One-time setup (replace `<owner>/<repo>` and the resource group if you change it):

```bash
SUB=$(az account show --query id -o tsv)
RG=rg-soil-nutrient-report
az provider register -n Microsoft.App -n Microsoft.OperationalInsights -n Microsoft.ContainerRegistry
az group create -n $RG -l eastus
APP_ID=$(az ad app create --display-name soil-nutrient-report-deploy --query appId -o tsv)
az ad sp create --id "$APP_ID"
az ad app federated-credential create --id "$APP_ID" --parameters '{
  "name": "github-main",
  "issuer": "https://token.actions.githubusercontent.com",
  "subject": "repo:<owner>/<repo>:ref:refs/heads/main",
  "audiences": ["api://AzureADTokenExchange"]}'
# Owner on this one resource group: Bicep creates a role assignment (AcrPull), which needs it.
az role assignment create --assignee "$APP_ID" --role Owner --scope "/subscriptions/$SUB/resourceGroups/$RG"
```

Then add repository secrets `AZURE_CLIENT_ID` (the `$APP_ID`), `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, and run the workflow. Status: the Bicep compiles cleanly with `az bicep build`; the workflow passes `actionlint`; it has not been run against a real subscription yet.

## Design decisions and trade-offs

- **Minimal API, not controllers.** One endpoint and a health check do not need the controller ceremony. The endpoint is a single line that calls the use case; behaviour lives in testable classes.
- **Three layers, kept thin.** The domain calculator has no dependencies, so the one piece of real logic is trivially unit-tested. Application owns validation and the price interface. Api is wiring. More layers (repositories, mediators) would be decoration at this size.
- **Prices in config behind an interface.** Prices change and are not code. `INutrientPriceProvider` lets a database or pricing service replace the JSON file without touching the domain. The file is read once at startup and the app refuses to start if a nutrient has no price.
- **Fail loudly.** Missing readings, prices or configuration throw; invalid input returns field-level ProblemDetails. There are no silent defaults except the documented 6-inch sample depth.
- **Round at the edge.** The calculator keeps full `decimal` precision; money is rounded to cents once, when building the response.
- **Web goes through a server route.** The browser never needs the API's address, CORS is not required in the standard path, and the API can sit on internal ingress. The cost is one extra hop.
- **Telemetry is opt-in.** OpenTelemetry/Application Insights only turns on when the connection string is present, so local runs and tests stay quiet.
- **Bicep over Terraform.** Native to Azure and no state backend to manage for a single-environment sample.

## Deliberately out of scope / next steps

- Authentication and per-user accounts.
- Persistence: saved fields, lab-report history, price history. Reports are computed on demand and not stored.
- Multi-field reports and CSV/PDF export.
- Real price sources and more nutrients (see [add-nutrient skill](.claude/skills/add-nutrient/SKILL.md) for the path).
- A Terraform alternative, staging/prod environments, custom domain and a WAF.
- Browser end-to-end tests in CI (the outcome was checked manually through Docker Compose and a headless browser).

## Repository layout

```
api/     .NET solution: src/{Domain,Application,Api}, tests/SoilReport.Tests, Dockerfile
web/     Next.js app, Vitest tests, Dockerfile
infra/   main.bicep + parameters
.github/ workflows: ci, deploy-azure, claude-review
.claude/ CLAUDE.md, add-nutrient skill, secret-file hook
```

MIT licensed.
