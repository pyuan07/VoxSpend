import { describe, expect, it } from "vitest";
import { getPresetRange, getPreviousRange } from "./reportPeriods";

const today = new Date(2026, 2, 31);

describe("getPreviousRange", () => {
  it("compares a running month with the same days of the month before", () => {
    const march10 = getPresetRange("thisMonth", new Date(2026, 2, 10));
    expect(getPreviousRange("thisMonth", march10)).toEqual({ startDate: "2026-02-01", endDate: "2026-02-10" });
    // February has no 31st: its last day
    expect(getPreviousRange("thisMonth", getPresetRange("thisMonth", today))).toEqual({
      startDate: "2026-02-01",
      endDate: "2026-02-28",
    });
  });

  it("compares all of a short month with all of a longer one", () => {
    expect(getPreviousRange("thisMonth", { startDate: "2026-04-01", endDate: "2026-04-30" })).toEqual({
      startDate: "2026-03-01",
      endDate: "2026-03-31",
    });
  });

  it("compares a finished month with the whole month before", () => {
    const february = getPresetRange("lastMonth", today);
    expect(getPreviousRange("lastMonth", february)).toEqual({ startDate: "2026-01-01", endDate: "2026-01-31" });
  });

  it("steps back by the length of a longer period", () => {
    expect(getPreviousRange("last3Months", { startDate: "2026-01-01", endDate: "2026-03-10" })).toEqual({
      startDate: "2025-10-01",
      endDate: "2025-12-10",
    });
  });

  it("compares a custom range with the same number of days right before it", () => {
    expect(getPreviousRange("custom", { startDate: "2026-03-08", endDate: "2026-03-14" })).toEqual({
      startDate: "2026-03-01",
      endDate: "2026-03-07",
    });
  });
});
