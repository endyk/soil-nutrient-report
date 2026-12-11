// @vitest-environment jsdom
import { act, cleanup, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { RecentReports } from "./recent-reports";

const reports = [
  { id: "a", createdAt: "2026-12-11T10:00:00Z", fieldName: "North 80", region: "Delta", totalValue: 100 },
  { id: "b", createdAt: "2026-12-10T10:00:00Z", fieldName: "South 40", region: "Delta", totalValue: 50 },
];
const row = (name: string) => screen.getByText(name).closest("li");

describe("RecentReports highlight", () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => {
    cleanup();
    vi.useRealTimers();
  });

  it("lights the just-saved row, then lets it fade out over 1.5s", async () => {
    render(<RecentReports reports={reports} activeId="a" highlightId="a" onOpen={() => undefined} />);

    expect(row("North 80")?.className).toContain("bg-emerald-50");
    expect(row("South 40")?.className).not.toContain("bg-emerald-50");

    await act(() => vi.advanceTimersByTimeAsync(100));

    const faded = row("North 80")?.className ?? "";
    expect(faded).not.toContain("bg-emerald-50");
    expect(faded).toContain("duration-[1500ms]");
    expect(faded).toContain("transition-colors");
  });

  it("highlights nothing when nothing was just saved", () => {
    render(<RecentReports reports={reports} activeId="a" highlightId={null} onOpen={() => undefined} />);

    expect(row("North 80")?.className).not.toContain("bg-emerald-50");
  });
});
