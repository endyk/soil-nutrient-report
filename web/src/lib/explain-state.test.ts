import { describe, expect, it } from "vitest";
import north80Report from "./__fixtures__/north-80-report.json";
import north80Request from "./__fixtures__/north-80-request.json";
import { requestExplanation } from "./explain-state";
import { parseReportInput } from "./report-parsers";

const input = parseReportInput(north80Request);

function routeReturns(status: number, body: unknown, calls: { url: string; body: unknown }[] = []): typeof fetch {
  return async (url, init) => {
    calls.push({ url: String(url), body: typeof init?.body === "string" ? JSON.parse(init.body) : undefined });
    return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
  };
}

describe("requestExplanation", () => {
  it("posts the calculated report's input to our route and returns the summary", async () => {
    const calls: { url: string; body: unknown }[] = [];
    const envelope = { kind: "ok", explanation: { report: north80Report, summary: "Worth $6,470 in total.", model: "claude-haiku-5-5" } };

    const state = await requestExplanation(input, routeReturns(200, envelope, calls));

    expect(calls[0]?.url).toBe("/api/report/explain");
    expect(calls[0]?.body).toMatchObject({ fieldName: "North 80", acres: 80 });
    expect(state).toEqual({ kind: "done", summary: "Worth $6,470 in total.", model: "claude-haiku-5-5" });
  });

  it("shows the ProblemDetails title in place when the API says no (no key, failed number check)", async () => {
    const state = await requestExplanation(input, routeReturns(200, { kind: "problem", title: "AI summary is not configured: set ANTHROPIC_API_KEY" }));

    expect(state).toEqual({ kind: "failed", title: "AI summary is not configured: set ANTHROPIC_API_KEY" });
  });

  it("shows the web server's message when our route itself fails", async () => {
    const state = await requestExplanation(input, routeReturns(502, { message: "The report service is unavailable. Try again shortly." }));

    expect(state).toEqual({ kind: "failed", title: "The report service is unavailable. Try again shortly." });
  });

  it("reports invalid inputs as a failure naming the first field error", async () => {
    const state = await requestExplanation(input, routeReturns(200, { kind: "invalid", errors: { region: ["Region is required."] } }));

    expect(state).toEqual({ kind: "failed", title: "The report inputs are no longer valid. region: Region is required." });
  });

  it("rejects an envelope it does not understand", async () => {
    await expect(requestExplanation(input, routeReturns(200, { kind: "surprise" }))).rejects.toThrow("Unexpected response from the web server.");
  });
});
