---
name: add-nutrient
description: Add a new nutrient (for example Sulfur) to the soil report end to end, tests first. Use when asked to support another nutrient in the calculation, API or UI.
---

# Add a nutrient

Work test-first and keep each step green before moving on. The nutrient list is an enum, so the compiler points at most of what you need to touch.

1. **Domain test.** In `api/tests/SoilReport.Tests/Domain/NutrientValueCalculatorTests.cs`, extend the `Prices` and `Sample` helpers with the new nutrient and add a test for its lb/acre, total and value. Run the tests and watch them fail.
2. **Domain code.** Add the value to `Nutrient` in `api/src/SoilReport.Domain/Nutrient.cs`. `NutrientValueCalculator` iterates the enum, so it needs no change. Make the domain tests pass.
3. **Prices.** Add a synthetic `pricesPerPound` entry (key = enum name) to `api/src/SoilReport.Api/prices.json`. `JsonFilePriceProvider` throws at startup if it is missing; add a case to `JsonFilePriceProviderTests`.
4. **Request and validation.** Add a nullable `decimal?` property to `ReportRequest`, a `CheckPpm(errors, "<camelCaseName>", ...)` line in `ReportRequestValidator`, and the mapping in `SoilReportService`. Write the validator and service tests first.
5. **API contract.** `ReportResponse` carries `Nutrient` as a string, so no change is expected. Update the expectations in `ReportEndpointTests` and run the endpoint tests.
6. **Web.** Add the name to `Nutrient` and `FieldKey` in `web/src/lib/report-types.ts`, to `NUTRIENTS` and the type guard in `web/src/lib/api-client.ts`, to `ReportInput`, `readInput` and `FIELDS` in the form, and to `report-input.ts`. Update `api-client.test.ts` fixtures.
7. **Prove it.** Run the API tests, then `npm run lint && npm run typecheck && npm test && npm run build` in `web/`, then `docker compose up --build` and submit the form. Check the new row and the total against a hand calculation.

Do not hand-edit generated output, round inside the calculator, or add a default price for a missing nutrient.
