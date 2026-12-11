import { describe, expect, it } from "vitest";
import { formatPounds, formatUsd } from "./format";

describe("formatUsd", () => {
  it("formats with grouping and two decimals", () => {
    expect(formatUsd(20700)).toBe("$20,700.00");
  });

  it("keeps cents", () => {
    expect(formatUsd(0.44)).toBe("$0.44");
  });
});

describe("formatPounds", () => {
  it("groups thousands and drops trailing zeros", () => {
    expect(formatPounds(30000)).toBe("30,000");
    expect(formatPounds(40)).toBe("40");
  });

  it("limits to two decimals", () => {
    expect(formatPounds(1.23456)).toBe("1.23");
  });
});
