import { describe, expect, it, vi } from "vitest";
import { generateReport, type ReportInput } from "./api-client";

const input: ReportInput = {
  fieldName: "North 40",
  acres: 100,
  sampleDepthInches: 6,
  nitrogen: 20,
  phosphorus: 30,
  potassium: 150,
};

const apiReport = {
  fieldName: "North 40",
  acres: 100,
  sampleDepthInches: 6,
  lines: [
    { nutrient: "Nitrogen", ppm: 20, poundsPerAcre: 40, totalPounds: 4000, pricePerPound: 0.6, value: 2400 },
    { nutrient: "Phosphorus", ppm: 30, poundsPerAcre: 60, totalPounds: 6000, pricePerPound: 0.8, value: 4800 },
    { nutrient: "Potassium", ppm: 150, poundsPerAcre: 300, totalPounds: 30000, pricePerPound: 0.45, value: 13500 },
  ],
  totalValue: 20700,
  disclaimer: "Illustrative calculation with synthetic prices. Not agronomic, financial or tax advice.",
};

function jsonResponse(status: number, body: unknown, contentType = "application/json"): Response {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": contentType } });
}

describe("generateReport", () => {
  it("posts the input to the API and returns the parsed report", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(jsonResponse(200, apiReport));

    const result = await generateReport(input, "http://api:8080", fetchMock);

    expect(fetchMock).toHaveBeenCalledWith(
      "http://api:8080/api/reports",
      expect.objectContaining({ method: "POST", body: JSON.stringify(input) }),
    );
    expect(result).toEqual({ kind: "ok", report: apiReport });
  });

  it("maps a 400 ProblemDetails to field errors", async () => {
    const problem = { title: "One or more validation errors occurred.", status: 400, errors: { acres: ["Acres must be greater than zero."] } };
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(jsonResponse(400, problem, "application/problem+json"));

    const result = await generateReport(input, "http://api:8080", fetchMock);

    expect(result).toEqual({ kind: "invalid", errors: { acres: ["Acres must be greater than zero."] } });
  });

  it("throws on an unexpected status instead of guessing", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(jsonResponse(500, { title: "boom" }));

    await expect(generateReport(input, "http://api:8080", fetchMock)).rejects.toThrow(/500/);
  });

  it("throws when a 200 response does not match the contract", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(jsonResponse(200, { fieldName: "x" }));

    await expect(generateReport(input, "http://api:8080", fetchMock)).rejects.toThrow(/contract/i);
  });
});
