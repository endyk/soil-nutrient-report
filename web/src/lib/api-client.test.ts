import { describe, expect, it } from "vitest";
import explainNotConfigured from "./__fixtures__/explain-not-configured.json";
import invalid from "./__fixtures__/invalid-response.json";
import north80Report from "./__fixtures__/north-80-report.json";
import north80Request from "./__fixtures__/north-80-request.json";
import { calculateReport, explainReport, getReport, listReports, saveReport } from "./api-client";
import { parseReportInput } from "./report-parsers";

const input = parseReportInput(north80Request);

function fakeFetch(status: number, body: unknown, calls: { url: string; init?: RequestInit }[] = []): typeof fetch {
  return async (url, init) => {
    calls.push({ url: String(url), init });
    return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
  };
}

describe("api-client", () => {
  it("calculate posts to /api/reports and parses the report", async () => {
    const calls: { url: string; init?: RequestInit }[] = [];

    const result = await calculateReport(input, "http://api", fakeFetch(200, north80Report, calls));

    expect(calls[0]?.url).toBe("http://api/api/reports");
    expect(result).toMatchObject({ kind: "ok", report: { totalValue: 6470 } });
  });

  it("calculate maps a 400 to field errors", async () => {
    const result = await calculateReport(input, "http://api", fakeFetch(400, invalid));

    expect(result).toMatchObject({ kind: "invalid", errors: { region: ["Region is required."] } });
  });

  it("save posts to /reports and expects 201", async () => {
    const calls: { url: string; init?: RequestInit }[] = [];
    const body = { id: "id-1", createdAt: "2026-12-11T10:00:00+00:00", report: north80Report };

    const result = await saveReport(input, "http://api", fakeFetch(201, body, calls));

    expect(calls[0]?.url).toBe("http://api/reports");
    expect(result).toMatchObject({ kind: "ok", saved: { id: "id-1" } });
  });

  it("an unexpected status throws instead of being swallowed", async () => {
    await expect(saveReport(input, "http://api", fakeFetch(500, {}))).rejects.toThrow(/500/);
    await expect(listReports("http://api", fakeFetch(502, {}))).rejects.toThrow(/502/);
  });

  it("get maps 404 to not-found", async () => {
    expect(await getReport("x", "http://api", fakeFetch(404, {}))).toEqual({ kind: "not-found" });
  });

  describe("explain", () => {
    const explanation = { report: north80Report, summary: "North 80 holds $6,470 of nutrient value.", model: "claude-haiku-5-5" };

    it("posts to /api/reports/explain and parses report, summary and model", async () => {
      const calls: { url: string; init?: RequestInit }[] = [];

      const result = await explainReport(input, "http://api", fakeFetch(200, explanation, calls));

      expect(calls[0]?.url).toBe("http://api/api/reports/explain");
      expect(result).toMatchObject({
        kind: "ok",
        explanation: { summary: "North 80 holds $6,470 of nutrient value.", model: "claude-haiku-5-5", report: { totalValue: 6470 } },
      });
    });

    it("keeps the ProblemDetails title for a 503 (no key configured)", async () => {
      const result = await explainReport(input, "http://api", fakeFetch(503, explainNotConfigured));

      expect(result).toEqual({ kind: "problem", title: "AI summary is not configured: set ANTHROPIC_API_KEY" });
    });

    it("keeps the ProblemDetails title for a 502 (failed number check)", async () => {
      const problem = { title: "summary failed number check: 9,999", status: 502 };

      const result = await explainReport(input, "http://api", fakeFetch(502, problem));

      expect(result).toEqual({ kind: "problem", title: "summary failed number check: 9,999" });
    });

    it("keeps the ProblemDetails title for a 429 (rate limited)", async () => {
      const problem = { title: "Too many summary requests, try again in a minute", status: 429 };

      const result = await explainReport(input, "http://api", fakeFetch(429, problem));

      expect(result).toEqual({ kind: "problem", title: "Too many summary requests, try again in a minute" });
    });

    it("maps a 400 to field errors", async () => {
      const result = await explainReport(input, "http://api", fakeFetch(400, invalid));

      expect(result).toMatchObject({ kind: "invalid", errors: { region: ["Region is required."] } });
    });

    it("throws on any other status", async () => {
      await expect(explainReport(input, "http://api", fakeFetch(500, {}))).rejects.toThrow("Explain returned unexpected status 500.");
    });
  });
});
