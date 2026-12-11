// @vitest-environment jsdom
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import north80Report from "@/lib/__fixtures__/north-80-report.json";
import north80Request from "@/lib/__fixtures__/north-80-request.json";
import referenceOptions from "@/lib/__fixtures__/reference-options.json";
import { parseReferenceOptions } from "@/lib/report-parsers";
import { ReportWorkbench } from "./report-workbench";

function json(body: unknown): Response {
  return new Response(JSON.stringify(body), { status: 200, headers: { "content-type": "application/json" } });
}

function stubApi() {
  const fetchStub = vi.fn(async (url: string) => {
    if (url === "/api/sample") return json(north80Request);
    if (url === "/api/report") return json({ kind: "ok", report: north80Report });
    throw new Error(`Unexpected fetch ${url}`);
  });
  vi.stubGlobal("fetch", fetchStub);
}

function renderWorkbench() {
  render(<ReportWorkbench options={parseReferenceOptions(referenceOptions)} initialRecent={[]} />);
}

describe("ReportWorkbench sample confirmation", () => {
  beforeEach(stubApi);
  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it("confirms the loaded sample with its field name, acres and sample count", async () => {
    renderWorkbench();

    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));

    const status = await screen.findByRole("status");
    expect(status.textContent).toBe("North 80 sample loaded (80 acres, 8 samples). Choose Calculate report.");
  });

  it("clears the confirmation when the report is calculated", async () => {
    renderWorkbench();
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await screen.findByRole("status");

    fireEvent.click(screen.getByRole("button", { name: "Calculate report" }));

    await waitFor(() => expect(screen.queryByRole("status")).toBeNull());
  });

  it("clears the confirmation when the form is edited", async () => {
    renderWorkbench();
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await screen.findByRole("status");

    fireEvent.change(screen.getByLabelText("Field acres"), { target: { value: "81" } });

    expect(screen.queryByRole("status")).toBeNull();
  });
});
