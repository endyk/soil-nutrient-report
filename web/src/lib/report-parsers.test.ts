import { describe, expect, it } from "vitest";
import invalid from "./__fixtures__/invalid-response.json";
import north80Report from "./__fixtures__/north-80-report.json";
import north80Request from "./__fixtures__/north-80-request.json";
import referenceOptions from "./__fixtures__/reference-options.json";
import { parseFieldErrors, parseReferenceOptions, parseReport, parseReportInput, parseReportSummaries, parseSavedReport } from "./report-parsers";

// The fixtures are real responses captured from the running API (see AGENTS notes in the README).
describe("parseReport", () => {
  it("reads the captured North 80 report, including $0 rows with their reason", () => {
    const report = parseReport(north80Report);

    expect(report.totalValue).toBe(6470);
    expect(report.lines.map((l) => l.nutrient)).toEqual(["N", "P", "K", "S", "Zn"]);
    expect(report.lines[0]).toMatchObject({ value: 0, note: "no excess over baseline" });
    expect(report.lines[1]).toMatchObject({ value: 1904, note: null, priceEffectiveDate: "2022-01-01" });
    expect(report.amortization.schedule).toHaveLength(4);
    expect(report.amortization.schedule[3]?.remaining).toBe(0);
    expect(report.historyMissing).toBe(false);
  });

  it("rejects a response whose shape does not match the contract", () => {
    expect(() => parseReport({ ...north80Report, totalValue: "6470" })).toThrow(/totalValue/);
    expect(() => parseReport({ ...north80Report, lines: [{ nutrient: "N" }] })).toThrow();
  });
});

describe("other parsers", () => {
  it("reads a saved report", () => {
    const saved = parseSavedReport({ id: "abc", createdAt: "2026-12-11T10:00:00+00:00", report: north80Report });
    expect(saved.id).toBe("abc");
    expect(saved.report.fieldName).toBe("North 80");
  });

  it("reads summaries and rejects a non-array", () => {
    const list = parseReportSummaries([{ id: "1", createdAt: "x", fieldName: "A", region: "R", totalValue: 5 }]);
    expect(list[0]?.totalValue).toBe(5);
    expect(() => parseReportSummaries({})).toThrow();
  });

  it("reads the reference options", () => {
    const options = parseReferenceOptions(referenceOptions);
    expect(options.nutrients).toHaveLength(5);
    expect(options.regions).toContain("Central Plains");
  });

  it("reads field errors keyed by JSON path", () => {
    expect(parseFieldErrors(invalid).samples).toEqual(["At least one grid sample is required."]);
    expect(() => parseFieldErrors({ errors: { acres: "nope" } })).toThrow(/malformed/);
  });

  it("reads the sample field as a request", () => {
    const input = parseReportInput(north80Request);
    expect(input.samples).toHaveLength(8);
    expect(input.history[1]).toMatchObject({ year: 2024, crop: "soybeans" });
  });

  it("rejects a request body that is not an object", () => {
    expect(() => parseReportInput([])).toThrow(/object/);
    expect(() => parseReportInput({ fieldName: 1 })).toThrow(/fieldName/);
  });
});
