// @vitest-environment jsdom
import "@/lib/__fixtures__/animation-event-stub";
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FadingNote } from "./fading-note";

describe("FadingNote", () => {
  afterEach(cleanup);

  it("runs the CSS fade animation and asks to be removed only when it ends", () => {
    const onExpire = vi.fn();
    render(<FadingNote className="" text="Saved." onExpire={onExpire} />);
    const note = screen.getByRole("status");

    expect(note.className).toContain("fading-note");
    expect(onExpire).not.toHaveBeenCalled();

    fireEvent.animationEnd(note);

    expect(onExpire).toHaveBeenCalledTimes(1);
  });

  it("keeps the caller's className alongside the animation", () => {
    render(<FadingNote className="text-sm" text="Saved." onExpire={() => undefined} />);

    expect(screen.getByRole("status").className).toContain("text-sm");
  });
});
