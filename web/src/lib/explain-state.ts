import { parseExplanation, parseFieldErrors } from "./report-parsers";
import { isRecord, readString } from "./readers";
import type { ReportInput } from "./report-types";

export type ExplainState =
  | { kind: "idle" }
  | { kind: "loading" }
  | { kind: "done"; summary: string; model: string }
  | { kind: "failed"; title: string };

/**
 * Asks our route handler to explain the report that `input` produces. The server recomputes the report from `input`,
 * so the summary always describes the numbers on screen as long as `input` is the one that produced them.
 */
export async function requestExplanation(input: ReportInput, fetchImpl: typeof fetch = fetch): Promise<ExplainState> {
  const response = await fetchImpl("/api/report/explain", {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify(input),
  });
  const body: unknown = await response.json();
  if (!isRecord(body)) throw new Error("Unexpected response from the web server.");

  // Our own route failing (config, upstream down) answers { message } with a non-2xx status.
  if (!response.ok) return { kind: "failed", title: readString(body, "message") };

  if (body.kind === "ok") {
    const explanation = parseExplanation(body.explanation);
    return { kind: "done", summary: explanation.summary, model: explanation.model };
  }
  if (body.kind === "problem") return { kind: "failed", title: readString(body, "title") };
  if (body.kind === "invalid") {
    const [first] = Object.entries(parseFieldErrors({ errors: body.errors }));
    if (first === undefined) throw new Error("The web server reported invalid input without naming a field.");
    return { kind: "failed", title: `The report inputs are no longer valid. ${first[0]}: ${first[1].join(" ")}` };
  }
  throw new Error("Unexpected response from the web server.");
}
