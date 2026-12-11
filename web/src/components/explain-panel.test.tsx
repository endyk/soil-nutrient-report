import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import { ExplainPanel } from "./explain-panel";

const noop = () => undefined;

describe("ExplainPanel", () => {
  it("idle: offers the button and shows no summary", () => {
    const html = renderToStaticMarkup(<ExplainPanel state={{ kind: "idle" }} onExplain={noop} />);

    expect(html).toContain("Explain this report");
    expect(html).not.toContain("AI-generated summary");
    expect(html).not.toMatch(/<button[^>]*\sdisabled=""/);
  });

  it("loading: shows a busy state and disables the button", () => {
    const html = renderToStaticMarkup(<ExplainPanel state={{ kind: "loading" }} onExplain={noop} />);

    expect(html).toContain("Writing the explanation");
    expect(html).toMatch(/<button[^>]*\sdisabled=""/);
    expect(html).toContain('aria-busy="true"');
  });

  it("done: shows the summary under the label that says every number was checked", () => {
    const html = renderToStaticMarkup(
      <ExplainPanel state={{ kind: "done", summary: "North 80 holds $6,470 of nutrient value.", model: "claude-haiku-5-5" }} onExplain={noop} />,
    );

    expect(html).toContain("AI-generated summary. Every number was checked against the report.");
    expect(html).toContain("North 80 holds $6,470 of nutrient value.");
    expect(html).toContain("claude-haiku-5-5");
  });

  it("failed: shows the ProblemDetails title in place as an alert", () => {
    const html = renderToStaticMarkup(
      <ExplainPanel state={{ kind: "failed", title: "AI summary is not configured: set ANTHROPIC_API_KEY" }} onExplain={noop} />,
    );

    expect(html).toContain('role="alert"');
    expect(html).toContain("AI summary is not configured: set ANTHROPIC_API_KEY");
    expect(html).not.toContain("AI-generated summary");
  });
});
