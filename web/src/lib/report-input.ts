import type { ReportInput } from "./api-client";

const NUMERIC_KEYS = ["acres", "sampleDepthInches", "nitrogen", "phosphorus", "potassium"] as const;

/** Boundary check for what the browser sends to our route handler. Semantic rules live in the API. */
export function parseReportInput(body: unknown): ReportInput {
  if (typeof body !== "object" || body === null || Array.isArray(body)) {
    throw new Error("Request body must be a JSON object.");
  }
  const record = body as Record<string, unknown>;
  if (typeof record.fieldName !== "string") {
    throw new Error("fieldName must be a string.");
  }
  const numbers: Record<(typeof NUMERIC_KEYS)[number], number | null> = {
    acres: null,
    sampleDepthInches: null,
    nitrogen: null,
    phosphorus: null,
    potassium: null,
  };
  for (const key of NUMERIC_KEYS) {
    const value = record[key];
    if (value !== null && (typeof value !== "number" || !Number.isFinite(value))) {
      throw new Error(`${key} must be a finite number or null.`);
    }
    numbers[key] = value;
  }
  return { fieldName: record.fieldName, ...numbers };
}
