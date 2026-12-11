---
name: add-nutrient
description: Add a new nutrient (for example Boron) to the soil report end to end, tests first. Use when asked to support another nutrient in the calculation, API or UI.
---

# Add a nutrient

Nutrients are data, not code. A nutrient is a code and a name in `reference-data.json`, plus a value in every section that is keyed by nutrient. Work test-first and keep each step green before moving on.

1. **Test.** In `api/tests/SoilReport.Tests/Domain/TestData.cs` add the nutrient to `Reference()` (nutrient list, baseline, price points, crop removal) and to the sample builders, then add a domain test for its excess and value in `NutrientValueCalculatorTests.cs`. Run it and watch it fail.
2. **Reference data.** Add the nutrient to `api/src/SoilReport.Api/reference-data.json`: `nutrients`, every region's `baselinePoundsPerAcre`, every `prices` entry's `pricePerPound`, and every crop's `removalPoundsPerUnit` (synthetic values). `ReferenceData` throws at startup if any section is missing the nutrient.
3. **Sample.** Add a ppm value for it to every grid sample (and applied pounds, if any) in `api/src/SoilReport.Api/sample-fields/north-80.json`. The validator requires a ppm reading for every configured nutrient.
4. **Domain code.** Nothing to change: `NutrientValueCalculator` iterates the configured nutrients. If the new nutrient changes the seeded field's numbers, update the hand-computed expectations in `North80_MatchesTheHandComputedReport` and in `ReportEndpointTests`, showing the arithmetic in the comment.
5. **Web.** Nothing to change in code: the form columns and report rows come from `/reference-options` and the report response. Refresh the captured fixtures in `web/src/lib/__fixtures__` from the running API and fix any expectation that counted five nutrients.
6. **MCP.** Nothing to change: nutrient codes are free-form keys in the request models.
7. **Prove it.** Run the API tests, the web gates, then `docker compose up --build`, load the North 80 sample and check the new row and the total against a hand calculation.

Do not hand-edit generated output, round inside the calculator, or add a default price, baseline or ppm for a missing nutrient.
