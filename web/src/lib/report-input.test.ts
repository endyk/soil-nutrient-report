import { describe, expect, it } from "vitest";
import { parseReportInput } from "./report-input";

describe("parseReportInput", () => {
  it("accepts numbers and nulls", () => {
    const body = { fieldName: "F", acres: 1, sampleDepthInches: null, nitrogen: 0, phosphorus: 2, potassium: 3 };
    expect(parseReportInput(body)).toEqual(body);
  });

  it("rejects a non-object body", () => {
    expect(() => parseReportInput("nope")).toThrow(/object/);
  });

  it("rejects a non-numeric measurement instead of coercing it", () => {
    const body = { fieldName: "F", acres: "100", sampleDepthInches: 6, nitrogen: 1, phosphorus: 2, potassium: 3 };
    expect(() => parseReportInput(body)).toThrow(/acres/);
  });
});
