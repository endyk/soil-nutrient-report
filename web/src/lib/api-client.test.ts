import { describe, expect, it } from "vitest";
import invalid from "./__fixtures__/invalid-response.json";
import north80Report from "./__fixtures__/north-80-report.json";
import north80Request from "./__fixtures__/north-80-request.json";
import { calculateReport, getReport, listReports, saveReport } from "./api-client";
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
});
