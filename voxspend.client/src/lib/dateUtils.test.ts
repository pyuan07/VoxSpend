import { describe, expect, it, vi } from "vitest";
import {
  dateRangeToFilterParams,
  formatDisplayDate,
  getLocalDateString,
  getTodayInUserTimezone,
  monthRange,
  parseDate,
  toLocalISOString,
} from "./dateUtils";

const ymd = (d: Date) => [d.getFullYear(), d.getMonth() + 1, d.getDate()];

describe("monthRange", () => {
  it("covers the whole month, leap days and December included", () => {
    expect(monthRange(2028, 2)).toEqual({ startDate: "2028-02-01", endDate: "2028-02-29" });
    expect(monthRange(2026, 12)).toEqual({ startDate: "2026-12-01", endDate: "2026-12-31" });
  });
});

describe("parseDate", () => {
  it("keeps the UTC calendar day of an ISO timestamp, at local midnight", () => {
    const d = parseDate("2026-03-31T23:30:00Z");
    expect(ymd(d)).toEqual([2026, 3, 31]);
    expect([d.getHours(), d.getMinutes()]).toEqual([0, 0]);
  });

  it("reads a plain YYYY-MM-DD as that local day", () => {
    expect(ymd(parseDate("2026-01-05"))).toEqual([2026, 1, 5]);
  });

  it("falls back to now for empty or invalid input", () => {
    vi.spyOn(console, "warn").mockImplementation(() => {});
    const before = Date.now();
    for (const input of [undefined, "", "2026-13-99Tnope", "not a date"]) {
      expect(parseDate(input).getTime()).toBeGreaterThanOrEqual(before - 1);
    }
  });

  it("parses other formats Date understands", () => {
    expect(ymd(parseDate("2026/02/03"))).toEqual([2026, 2, 3]);
  });
});

describe("getLocalDateString", () => {
  it("formats a date as yyyy-MM-dd", () => {
    expect(getLocalDateString(new Date(2026, 0, 9))).toBe("2026-01-09");
  });

  it("returns an empty string for missing or invalid dates", () => {
    expect(getLocalDateString(undefined)).toBe("");
    expect(getLocalDateString(new Date(Number.NaN))).toBe("");
  });
});

describe("formatDisplayDate", () => {
  it("formats a stored date as a long date", () => {
    expect(formatDisplayDate("2026-07-04")).toContain("2026");
    expect(formatDisplayDate("2026-07-04")).toMatch(/July|7月/);
  });

  it("says Invalid Date for an empty string", () => {
    expect(formatDisplayDate("")).toBe("Invalid Date");
  });
});

describe("dateRangeToFilterParams", () => {
  it("turns a range into start and end dates", () => {
    expect(dateRangeToFilterParams({ from: new Date(2026, 1, 1), to: new Date(2026, 1, 28) })).toEqual({
      startDate: "2026-02-01",
      endDate: "2026-02-28",
    });
  });

  it("leaves missing ends empty", () => {
    expect(dateRangeToFilterParams(undefined)).toEqual({ startDate: "", endDate: "" });
    expect(dateRangeToFilterParams({ from: new Date(2026, 1, 1), to: undefined })).toEqual({
      startDate: "2026-02-01",
      endDate: "",
    });
  });
});

describe("toLocalISOString", () => {
  it("stores the picked calendar day at UTC noon, whatever the local time", () => {
    expect(toLocalISOString(new Date(2026, 4, 17, 23, 59))).toBe("2026-05-17T12:00:00.000Z");
    expect(toLocalISOString(new Date(2026, 4, 17, 0, 1))).toBe("2026-05-17T12:00:00.000Z");
  });

  it("round-trips through parseDate to the same day", () => {
    const day = new Date(2026, 11, 31);
    expect(ymd(parseDate(toLocalISOString(day)))).toEqual([2026, 12, 31]);
  });

  it("returns an empty string for an invalid date", () => {
    expect(toLocalISOString(new Date(Number.NaN))).toBe("");
  });
});

describe("getTodayInUserTimezone", () => {
  it("is local midnight today", () => {
    const today = getTodayInUserTimezone();
    const now = new Date();
    expect(ymd(today)).toEqual(ymd(now));
    expect([today.getHours(), today.getMinutes(), today.getSeconds(), today.getMilliseconds()]).toEqual([0, 0, 0, 0]);
  });
});
