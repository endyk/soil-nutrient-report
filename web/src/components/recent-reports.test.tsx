// @vitest-environment jsdom
import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import { RecentReports } from "./recent-reports";

const reports = [
  { id: "a", createdAt: "2026-12-11T10:00:00Z", fieldName: "North 80", region: "Delta", totalValue: 100 },
  { id: "b", createdAt: "2026-12-10T10:00:00Z", fieldName: "South 40", region: "Delta", totalValue: 50 },
];
const row = (name: string) => screen.getByText(name).closest("li");

describe("RecentReports highlight", () => {
  afterEach(cleanup);

  it("runs the fade animation on the just-saved row only", () => {
    render(<RecentReports reports={reports} activeId="a" highlightId="a" onOpen={() => undefined} />);

    expect(row("North 80")?.className).toContain("row-flash");
    expect(row("South 40")?.className).not.toContain("row-flash");
  });

  it("highlights nothing when nothing was just saved", () => {
    render(<RecentReports reports={reports} activeId="a" highlightId={null} onOpen={() => undefined} />);

    expect(row("North 80")?.className).not.toContain("row-flash");
  });
});
