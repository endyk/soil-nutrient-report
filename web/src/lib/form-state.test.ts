import { describe, expect, it } from "vitest";
import north80Request from "./__fixtures__/north-80-request.json";
import { emptyForm, formFromInput, inputFromForm } from "./form-state";
import { parseReportInput } from "./report-parsers";

const CODES = ["N", "P", "K", "S", "Zn"];

describe("form state", () => {
  it("round-trips the North 80 sample through the form unchanged", () => {
    const input = parseReportInput(north80Request);

    expect(inputFromForm(formFromInput(input, CODES))).toEqual(input);
  });

  it("turns blank inputs into null so the API reports them as missing", () => {
    const form = emptyForm("Central Plains", CODES);
    const input = inputFromForm(form);

    expect(input.acres).toBeNull();
    expect(input.acquisitionDate).toBeNull();
    expect(input.samples).toHaveLength(1);
    expect(input.samples[0]?.ppm).toEqual({ N: null, P: null, K: null, S: null, Zn: null });
    expect(input.history).toEqual([]);
  });

  it("treats a history year with no crop as fallow (crop null)", () => {
    const form = emptyForm("Central Plains", CODES);
    form.history = [{ year: "2024", crop: "", yieldPerAcre: "", applied: { N: "10", P: "", K: "", S: "", Zn: "" } }];

    expect(inputFromForm(form).history[0]).toMatchObject({ year: 2024, crop: null, yieldPerAcre: null });
    expect(inputFromForm(form).history[0]?.appliedPoundsPerAcre.N).toBe(10);
  });

  it("throws on text that is not a number instead of guessing", () => {
    const form = emptyForm("Central Plains", CODES);
    form.acres = "abc";

    expect(() => inputFromForm(form)).toThrow(/acres/);
  });
});
