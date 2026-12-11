import {
  readArray,
  readBoolean,
  readNullableNumber,
  readNullableNumberMap,
  readNullableString,
  readNumber,
  readRecord,
  readString,
  readStringArray,
  type JsonRecord,
} from "./readers";
import type {
  AmortizationEntry,
  Explanation,
  FieldErrors,
  HistoryInput,
  NutrientLine,
  NutrientOption,
  ReferenceOptions,
  Report,
  ReportInput,
  ReportSummary,
  SampleInput,
  SavedReport,
} from "./report-types";

function parseLine(value: unknown): NutrientLine {
  const r = readRecord(value, "A report line");
  return {
    nutrient: readString(r, "nutrient"),
    name: readString(r, "name"),
    currentPoundsPerAcre: readNumber(r, "currentPoundsPerAcre"),
    adjustmentPoundsPerAcre: readNumber(r, "adjustmentPoundsPerAcre"),
    poundsPerAcreAtAcquisition: readNumber(r, "poundsPerAcreAtAcquisition"),
    baselinePoundsPerAcre: readNumber(r, "baselinePoundsPerAcre"),
    excessPoundsPerAcre: readNumber(r, "excessPoundsPerAcre"),
    excessTotalPounds: readNumber(r, "excessTotalPounds"),
    pricePerPound: readNumber(r, "pricePerPound"),
    priceEffectiveDate: readString(r, "priceEffectiveDate"),
    value: readNumber(r, "value"),
    note: readNullableString(r, "note"),
  };
}

function parseAmortizationEntry(value: unknown): AmortizationEntry {
  const r = readRecord(value, "An amortization entry");
  return { year: readNumber(r, "year"), amount: readNumber(r, "amount"), remaining: readNumber(r, "remaining") };
}

export function parseReport(body: unknown): Report {
  const r = readRecord(body, "The report");
  const amortization = readRecord(r.amortization, "'amortization'");
  return {
    fieldName: readString(r, "fieldName"),
    region: readString(r, "region"),
    acres: readNumber(r, "acres"),
    acquisitionDate: readString(r, "acquisitionDate"),
    sampledOn: readString(r, "sampledOn"),
    historyMissing: readBoolean(r, "historyMissing"),
    lines: readArray(r, "lines").map(parseLine),
    totalValue: readNumber(r, "totalValue"),
    warnings: readStringArray(r, "warnings"),
    amortization: {
      years: readNumber(amortization, "years"),
      schedule: readArray(amortization, "schedule").map(parseAmortizationEntry),
    },
    disclaimer: readString(r, "disclaimer"),
  };
}

export function parseExplanation(body: unknown): Explanation {
  const r = readRecord(body, "The explanation");
  return { report: parseReport(r.report), summary: readString(r, "summary"), model: readString(r, "model") };
}

/** A 502 or 503 from the explain endpoint is RFC 7807 ProblemDetails; the title is what the user is shown. */
export function parseProblemTitle(body: unknown): string {
  return readString(readRecord(body, "The problem response"), "title");
}

export function parseSavedReport(body: unknown): SavedReport {
  const r = readRecord(body, "The saved report");
  return { id: readString(r, "id"), createdAt: readString(r, "createdAt"), report: parseReport(r.report) };
}

export function parseReportSummaries(body: unknown): ReportSummary[] {
  if (!Array.isArray(body)) throw new Error("The report list must be an array.");
  return body.map((item) => {
    const r = readRecord(item, "A report summary");
    return {
      id: readString(r, "id"),
      createdAt: readString(r, "createdAt"),
      fieldName: readString(r, "fieldName"),
      region: readString(r, "region"),
      totalValue: readNumber(r, "totalValue"),
    };
  });
}

export function parseReferenceOptions(body: unknown): ReferenceOptions {
  const r = readRecord(body, "The reference options");
  const nutrients: NutrientOption[] = readArray(r, "nutrients").map((item) => {
    const n = readRecord(item, "A nutrient");
    return { code: readString(n, "code"), name: readString(n, "name") };
  });
  return { nutrients, regions: readStringArray(r, "regions"), crops: readStringArray(r, "crops") };
}

export function parseFieldErrors(body: unknown): FieldErrors {
  const r = readRecord(body, "The 400 response");
  const errors = readRecord(r.errors, "'errors'");
  const result: FieldErrors = {};
  for (const [key, messages] of Object.entries(errors)) {
    if (!Array.isArray(messages) || !messages.every((m): m is string => typeof m === "string")) {
      throw new Error(`The API returned malformed errors for '${key}'.`);
    }
    result[key] = messages;
  }
  return result;
}

function parseSample(value: unknown): SampleInput {
  const r = readRecord(value, "A sample");
  return {
    latitude: readNullableNumber(r, "latitude"),
    longitude: readNullableNumber(r, "longitude"),
    gridAcres: readNullableNumber(r, "gridAcres"),
    depthInches: readNullableNumber(r, "depthInches"),
    ppm: readNullableNumberMap(r, "ppm"),
  };
}

function parseHistory(value: unknown): HistoryInput {
  const r = readRecord(value, "A history year");
  return {
    year: readNullableNumber(r, "year"),
    crop: readNullableString(r, "crop"),
    yieldPerAcre: readNullableNumber(r, "yieldPerAcre"),
    appliedPoundsPerAcre: readNullableNumberMap(r, "appliedPoundsPerAcre"),
  };
}

/** Boundary check for what the browser sends to our route handlers. Semantic rules live in the API. */
export function parseReportInput(body: unknown): ReportInput {
  const r: JsonRecord = readRecord(body, "The request body");
  return {
    fieldName: readString(r, "fieldName"),
    region: readString(r, "region"),
    acres: readNullableNumber(r, "acres"),
    acquisitionDate: readNullableString(r, "acquisitionDate"),
    sampledOn: readNullableString(r, "sampledOn"),
    amortizationYears: readNullableNumber(r, "amortizationYears"),
    samples: readArray(r, "samples").map(parseSample),
    history: readArray(r, "history").map(parseHistory),
  };
}
