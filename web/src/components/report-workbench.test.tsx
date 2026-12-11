// @vitest-environment jsdom
import "@/lib/__fixtures__/animation-event-stub";
import { act, cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import north80Report from "@/lib/__fixtures__/north-80-report.json";
import north80Request from "@/lib/__fixtures__/north-80-request.json";
import referenceOptions from "@/lib/__fixtures__/reference-options.json";
import { parseReferenceOptions } from "@/lib/report-parsers";
import { ReportWorkbench } from "./report-workbench";

function json(body: unknown): Response {
  return new Response(JSON.stringify(body), { status: 200, headers: { "content-type": "application/json" } });
}

const SAVED_ID = "7d1c3e52-0f0a-4b52-9d3a-5b6f0c1e9a11";
const saved = () => ({ id: SAVED_ID, createdAt: "2026-12-11T10:00:00Z", report: north80Report });

function stubApi() {
  const fetchStub = vi.fn(async (url: string, init?: RequestInit) => {
    if (url === "/api/sample") return json(north80Request);
    if (url === "/api/report") return json({ kind: "ok", report: north80Report });
    if (url === "/api/reports" && init?.method === "POST") return json({ kind: "ok", saved: saved() });
    if (url === "/api/reports") return json([{ id: SAVED_ID, createdAt: "2026-12-11T10:00:00Z", fieldName: "North 80", region: "Central Plains", totalValue: 6470 }]);
    if (url === `/api/reports/${SAVED_ID}`) return json(saved());
    throw new Error(`Unexpected fetch ${url}`);
  });
  vi.stubGlobal("fetch", fetchStub);
  vi.stubGlobal("matchMedia", () => ({ matches: false }));
  Element.prototype.scrollIntoView = vi.fn();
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

describe("ReportWorkbench save", () => {
  beforeEach(stubApi);
  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it("says the report is in Recent reports and never shows its id", async () => {
    renderWorkbench();
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await screen.findByRole("status");
    fireEvent.click(screen.getByRole("button", { name: "Calculate report" }));
    fireEvent.click(await screen.findByRole("button", { name: "Save report" }));

    const note = await screen.findByText("Saved. North 80 is now in Recent reports.");

    expect(note.getAttribute("role")).toBe("status");
    expect(document.body.textContent).not.toContain(SAVED_ID);
    expect(screen.getByRole("button", { name: "Saved" })).toBeTruthy();
  });
});

describe("ReportWorkbench transient notes", () => {
  beforeEach(() => {
    stubApi();
    vi.useFakeTimers();
  });
  afterEach(() => {
    cleanup();
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  const settle = () => act(() => vi.advanceTimersByTimeAsync(0));
  const advance = (ms: number) => act(() => vi.advanceTimersByTimeAsync(ms));

  it("the saved note unmounts when its fade ends", async () => {
    renderWorkbench();
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await settle();
    fireEvent.click(screen.getByRole("button", { name: "Calculate report" }));
    await settle();
    fireEvent.click(screen.getByRole("button", { name: "Save report" }));
    await settle();
    expect(screen.getByText("Saved. North 80 is now in Recent reports.")).toBeTruthy();

    fireEvent.animationEnd(screen.getByText("Saved. North 80 is now in Recent reports."));

    expect(screen.queryByText("Saved. North 80 is now in Recent reports.")).toBeNull();
  });

  it("the sample note unmounts when its fade ends", async () => {
    renderWorkbench();
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await settle();
    expect(screen.getByRole("status")).toBeTruthy();

    fireEvent.animationEnd(screen.getByRole("status"));

    expect(screen.queryByRole("status")).toBeNull();
  });

  it("loading the sample again restarts the note (fresh element, fresh animation)", async () => {
    renderWorkbench();
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await settle();
    const first = screen.getByRole("status");
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await settle();

    const second = screen.getByRole("status");
    expect(second).not.toBe(first);
    expect(first.isConnected).toBe(false);
  });
});

describe("ReportWorkbench reveal", () => {
  const scrollIntoView = vi.fn();
  const recent = [{ id: SAVED_ID, createdAt: "2026-12-11T10:00:00Z", fieldName: "North 80", region: "Central Plains", totalValue: 6470 }];

  function stubMotion(reduced: boolean) {
    vi.stubGlobal("matchMedia", () => ({ matches: reduced }));
  }
  function renderWithRecent() {
    render(<ReportWorkbench options={parseReferenceOptions(referenceOptions)} initialRecent={recent} />);
  }

  beforeEach(() => {
    stubApi();
    stubMotion(false);
    scrollIntoView.mockClear();
    Element.prototype.scrollIntoView = scrollIntoView;
  });
  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it("opening a recent report scrolls the report section to the top smoothly and focuses its heading", async () => {
    renderWithRecent();

    fireEvent.click(screen.getByRole("button", { name: "Open" }));

    const heading = await screen.findByRole("heading", { name: "North 80" });
    await waitFor(() => expect(scrollIntoView).toHaveBeenCalledTimes(1));
    expect(scrollIntoView).toHaveBeenCalledWith({ behavior: "smooth", block: "start" });
    expect(scrollIntoView.mock.contexts[0]).toBe(heading.closest("section"));
    expect(document.activeElement).toBe(heading);
  });

  it("scrolls without animation under reduced motion", async () => {
    stubMotion(true);
    renderWithRecent();

    fireEvent.click(screen.getByRole("button", { name: "Open" }));

    await waitFor(() => expect(scrollIntoView).toHaveBeenCalledWith({ behavior: "auto", block: "start" }));
  });

  it("scrolls to the report after Calculate report succeeds", async () => {
    renderWithRecent();
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await screen.findByRole("status");
    expect(scrollIntoView).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Calculate report" }));

    await waitFor(() => expect(scrollIntoView).toHaveBeenCalledTimes(1));
  });

  it("does not scroll when the report is saved", async () => {
    renderWithRecent();
    fireEvent.click(screen.getByRole("button", { name: "Load North 80 sample" }));
    await screen.findByRole("status");
    fireEvent.click(screen.getByRole("button", { name: "Calculate report" }));
    fireEvent.click(await screen.findByRole("button", { name: "Save report" }));
    await screen.findByText("Saved. North 80 is now in Recent reports.");

    expect(scrollIntoView).toHaveBeenCalledTimes(1);
  });
});
