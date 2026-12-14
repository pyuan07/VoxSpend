import { describe, expect, it } from "vitest";
import { budgetBadgeKind, monthPacePercent, paceVerdict } from "./budgetPace";

describe("monthPacePercent", () => {
  it("is the share of the month elapsed, counting today", () => {
    expect(monthPacePercent(2026, 4, new Date(2026, 3, 15))).toBe(50); // 15 of 30 days
    expect(monthPacePercent(2026, 2, new Date(2026, 1, 28))).toBe(100);
    expect(monthPacePercent(2026, 1, new Date(2026, 0, 1))).toBe(3);
  });

  it("is null for any other month", () => {
    expect(monthPacePercent(2026, 3, new Date(2026, 3, 15))).toBeNull();
    expect(monthPacePercent(2025, 4, new Date(2026, 3, 15))).toBeNull();
  });
});

describe("paceVerdict", () => {
  it("allows a little slack either side", () => {
    expect(paceVerdict(60, 50)).toBe("ahead");
    expect(paceVerdict(54, 50)).toBe("onPace");
    expect(paceVerdict(46, 50)).toBe("onPace");
    expect(paceVerdict(30, 50)).toBe("behind");
  });
});

describe("budgetBadgeKind", () => {
  it("says ahead when an ok budget is spending faster than the month", () => {
    expect(budgetBadgeKind("ok", 75, 45)).toBe("ahead");
  });

  it("stays ok when on or under pace, or outside the current month", () => {
    expect(budgetBadgeKind("ok", 48, 45)).toBe("ok");
    expect(budgetBadgeKind("ok", 20, 45)).toBe("ok");
    expect(budgetBadgeKind("ok", 75, null)).toBe("ok");
  });

  it("keeps warning and exceeded as they are", () => {
    expect(budgetBadgeKind("warning", 86, 45)).toBe("warning");
    expect(budgetBadgeKind("exceeded", 120, 45)).toBe("exceeded");
  });
});
