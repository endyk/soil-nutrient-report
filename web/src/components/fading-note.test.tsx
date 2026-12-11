// @vitest-environment jsdom
import { act, cleanup, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { FadingNote } from "./fading-note";

function stubReducedMotion(reduced: boolean) {
  vi.stubGlobal("matchMedia", (query: string) => ({ matches: reduced && query === "(prefers-reduced-motion: reduce)" }));
}

const advance = (ms: number) => act(() => vi.advanceTimersByTimeAsync(ms));

describe("FadingNote", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    stubReducedMotion(false);
  });
  afterEach(() => {
    cleanup();
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  it("stays about 4s, fades out over 200ms, then asks to be removed", async () => {
    const onExpire = vi.fn();
    render(<FadingNote className="" text="Saved." onExpire={onExpire} />);
    const note = screen.getByRole("status");

    await advance(3900);
    expect(note.className).not.toContain("opacity-0");

    await advance(200);
    expect(note.className).toContain("opacity-0");
    expect(onExpire).not.toHaveBeenCalled();

    await advance(200);
    expect(onExpire).toHaveBeenCalledTimes(1);
  });

  it("under reduced motion it is removed at 4s without a fade", async () => {
    stubReducedMotion(true);
    const onExpire = vi.fn();
    render(<FadingNote className="" text="Saved." onExpire={onExpire} />);

    await advance(4000);

    expect(screen.getByRole("status").className).not.toContain("opacity-0");
    expect(onExpire).toHaveBeenCalledTimes(1);
  });

  it("leaves no timer behind when unmounted early", async () => {
    const onExpire = vi.fn();
    const { unmount } = render(<FadingNote className="" text="Saved." onExpire={onExpire} />);

    unmount();
    await advance(10_000);

    expect(onExpire).not.toHaveBeenCalled();
    expect(vi.getTimerCount()).toBe(0);
  });
});
