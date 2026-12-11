import {
  parseExplanation,
  parseFieldErrors,
  parseProblemTitle,
  parseReferenceOptions,
  parseReport,
  parseReportInput,
  parseReportSummaries,
  parseSavedReport,
} from "./report-parsers";
import type { Explanation, FieldErrors, ReferenceOptions, Report, ReportInput, ReportSummary, SavedReport } from "./report-types";

export type CalculateResult = { kind: "ok"; report: Report } | { kind: "invalid"; errors: FieldErrors };
export type SaveResult = { kind: "ok"; saved: SavedReport } | { kind: "invalid"; errors: FieldErrors };
export type ExplainResult =
  | { kind: "ok"; explanation: Explanation }
  | { kind: "invalid"; errors: FieldErrors }
  | { kind: "problem"; title: string };
export type GetResult = { kind: "ok"; saved: SavedReport } | { kind: "not-found" };

type Fetch = typeof fetch;

function postJson(url: string, body: unknown, fetchImpl: Fetch): Promise<Response> {
  return fetchImpl(url, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify(body),
    cache: "no-store",
  });
}

function unexpected(what: string, response: Response): Error {
  return new Error(`${what} returned unexpected status ${response.status}.`);
}

export async function calculateReport(input: ReportInput, apiBaseUrl: string, fetchImpl: Fetch = fetch): Promise<CalculateResult> {
  const response = await postJson(`${apiBaseUrl}/api/reports`, input, fetchImpl);
  if (response.status === 200) return { kind: "ok", report: parseReport(await response.json()) };
  if (response.status === 400) return { kind: "invalid", errors: parseFieldErrors(await response.json()) };
  throw unexpected("Calculate", response);
}

export async function saveReport(input: ReportInput, apiBaseUrl: string, fetchImpl: Fetch = fetch): Promise<SaveResult> {
  const response = await postJson(`${apiBaseUrl}/reports`, input, fetchImpl);
  if (response.status === 201) return { kind: "ok", saved: parseSavedReport(await response.json()) };
  if (response.status === 400) return { kind: "invalid", errors: parseFieldErrors(await response.json()) };
  throw unexpected("Save", response);
}

export async function explainReport(input: ReportInput, apiBaseUrl: string, fetchImpl: Fetch = fetch): Promise<ExplainResult> {
  const response = await postJson(`${apiBaseUrl}/api/reports/explain`, input, fetchImpl);
  if (response.status === 200) return { kind: "ok", explanation: parseExplanation(await response.json()) };
  if (response.status === 400) return { kind: "invalid", errors: parseFieldErrors(await response.json()) };
  // 429: rate limited. 502: the summary failed the number check. 503: no Anthropic key. All carry a ProblemDetails title meant for the user.
  if (response.status === 429 || response.status === 502 || response.status === 503) return { kind: "problem", title: parseProblemTitle(await response.json()) };
  throw unexpected("Explain", response);
}

export async function listReports(apiBaseUrl: string, fetchImpl: Fetch = fetch): Promise<ReportSummary[]> {
  const response = await fetchImpl(`${apiBaseUrl}/reports`, { cache: "no-store" });
  if (response.status !== 200) throw unexpected("List", response);
  return parseReportSummaries(await response.json());
}

export async function getReport(id: string, apiBaseUrl: string, fetchImpl: Fetch = fetch): Promise<GetResult> {
  const response = await fetchImpl(`${apiBaseUrl}/reports/${encodeURIComponent(id)}`, { cache: "no-store" });
  if (response.status === 200) return { kind: "ok", saved: parseSavedReport(await response.json()) };
  if (response.status === 404) return { kind: "not-found" };
  throw unexpected("Get", response);
}

export async function getReferenceOptions(apiBaseUrl: string, fetchImpl: Fetch = fetch): Promise<ReferenceOptions> {
  const response = await fetchImpl(`${apiBaseUrl}/reference-options`, { cache: "no-store" });
  if (response.status !== 200) throw unexpected("Reference options", response);
  return parseReferenceOptions(await response.json());
}

export async function getSampleField(name: string, apiBaseUrl: string, fetchImpl: Fetch = fetch): Promise<ReportInput> {
  const response = await fetchImpl(`${apiBaseUrl}/sample-fields/${encodeURIComponent(name)}`, { cache: "no-store" });
  if (response.status !== 200) throw unexpected("Sample field", response);
  return parseReportInput(await response.json());
}
