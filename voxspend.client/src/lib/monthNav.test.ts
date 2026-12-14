import { describe, expect, it } from "vitest";
import { currentYearMonth, formatYearMonth, isSameMonth, shortMonthNames, stepMonth } from "./monthNav";

describe("stepMonth", () => {
  it("moves within a year", () => {
    expect(stepMonth({ year: 2026, month: 5 }, 1)).toEqual({ year: 2026, month: 6 });
    expect(stepMonth({ year: 2026, month: 5 }, -2)).toEqual({ year: 2026, month: 3 });
  });

  it("rolls over the year in both directions", () => {
    expect(stepMonth({ year: 2026, month: 12 }, 1)).toEqual({ year: 2027, month: 1 });
    expect(stepMonth({ year: 2026, month: 1 }, -1)).toEqual({ year: 2025, month: 12 });
    expect(stepMonth({ year: 2026, month: 3 }, -15)).toEqual({ year: 2024, month: 12 });
    expect(stepMonth({ year: 2026, month: 3 }, 12)).toEqual({ year: 2027, month: 3 });
  });
});

describe("isSameMonth / currentYearMonth", () => {
  it("compares year and month", () => {
    expect(isSameMonth({ year: 2026, month: 4 }, { year: 2026, month: 4 })).toBe(true);
    expect(isSameMonth({ year: 2026, month: 4 }, { year: 2025, month: 4 })).toBe(false);
  });

  it("reads the month from a date", () => {
    expect(currentYearMonth(new Date(2026, 11, 14))).toEqual({ year: 2026, month: 12 });
  });
});

describe("formatYearMonth / shortMonthNames", () => {
  it("follows the app language", () => {
    expect(formatYearMonth({ year: 2026, month: 12 }, "en")).toBe("Dec 2026");
    expect(formatYearMonth({ year: 2026, month: 12 }, "en", "long")).toBe("December 2026");
    expect(formatYearMonth({ year: 2026, month: 12 }, "zh-CN")).toBe("2026年12月");
  });

  it("lists twelve months", () => {
    const names = shortMonthNames("en");
    expect(names).toHaveLength(12);
    expect(names[0]).toBe("Jan");
    expect(names[11]).toBe("Dec");
  });
});
