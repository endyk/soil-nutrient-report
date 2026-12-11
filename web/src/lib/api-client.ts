import type { FieldErrors, NutrientLine, Report } from "./report-types";

/** `null` means "not provided": the API reports it as a field error rather than us guessing a value. */
export interface ReportInput {
  fieldName: string;
  acres: number | null;
  sampleDepthInches: number | null;
  nitrogen: number | null;
  phosphorus: number | null;
  potassium: number | null;
}

export type ReportResult =
  | { kind: "ok"; report: Report }
  | { kind: "invalid"; errors: FieldErrors };

const NUTRIENTS = ["Nitrogen", "Phosphorus", "Potassium"];

export async function generateReport(
  input: ReportInput,
  apiBaseUrl: string,
  fetchImpl: typeof fetch = fetch,
): Promise<ReportResult> {
  const response = await fetchImpl(`${apiBaseUrl}/api/reports`, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify(input),
    cache: "no-store",
  });

  if (response.status === 200) {
    return { kind: "ok", report: parseReport(await response.json()) };
  }
  if (response.status === 400) {
    return { kind: "invalid", errors: parseFieldErrors(await response.json()) };
  }
  throw new Error(`Report API returned unexpected status ${response.status}.`);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function isNutrientLine(value: unknown): value is NutrientLine {
  return (
    isRecord(value) &&
    typeof value.nutrient === "string" &&
    NUTRIENTS.includes(value.nutrient) &&
    typeof value.ppm === "number" &&
    typeof value.poundsPerAcre === "number" &&
    typeof value.totalPounds === "number" &&
    typeof value.pricePerPound === "number" &&
    typeof value.value === "number"
  );
}

function parseReport(body: unknown): Report {
  if (
    !isRecord(body) ||
    typeof body.fieldName !== "string" ||
    typeof body.acres !== "number" ||
    typeof body.sampleDepthInches !== "number" ||
    typeof body.totalValue !== "number" ||
    typeof body.disclaimer !== "string" ||
    !Array.isArray(body.lines) ||
    !body.lines.every(isNutrientLine)
  ) {
    throw new Error("Report API response does not match the expected contract.");
  }
  return {
    fieldName: body.fieldName,
    acres: body.acres,
    sampleDepthInches: body.sampleDepthInches,
    lines: body.lines,
    totalValue: body.totalValue,
    disclaimer: body.disclaimer,
  };
}

function parseFieldErrors(body: unknown): FieldErrors {
  if (!isRecord(body) || !isRecord(body.errors)) {
    throw new Error("Report API 400 response has no field errors.");
  }
  const errors: FieldErrors = {};
  for (const [key, messages] of Object.entries(body.errors)) {
    if (!Array.isArray(messages) || !messages.every((m): m is string => typeof m === "string")) {
      throw new Error(`Report API returned malformed errors for '${key}'.`);
    }
    // Keys come from the API's own validator; the form only renders the ones it knows.
    (errors as Record<string, string[]>)[key] = messages;
  }
  return errors;
}
