import { describe, expect, it, vi } from "vitest";
import type { TFunction } from "i18next";
import {
  browserTimeZone,
  dayInZone,
  errorMessage,
  formatScheduleDate,
  frequencyLabel,
  toLocalMidnightIso,
} from "./recurringFormat";
import type { RecurrencePattern } from "../../types";

describe("recurringFormat", () => {
  it("reads the browser time zone, defaulting to UTC", () => {
    expect(browserTimeZone()).toBe(Intl.DateTimeFormat().resolvedOptions().timeZone || "UTC");
    vi.spyOn(Intl, "DateTimeFormat").mockImplementation(() => {
      throw new Error("no Intl");
    });
    expect(browserTimeZone()).toBe("UTC");
  });

  it("writes local midnight of the picked day with this browser's offset", () => {
    const day = new Date(2026, 0, 31, 15, 45);
    const iso = toLocalMidnightIso(day);
    expect(iso).toMatch(/^2026-01-31T00:00:00[+-]\d{2}:\d{2}$/);
    // The string describes the same instant as local midnight.
    expect(new Date(iso).getTime()).toBe(new Date(2026, 0, 31).getTime());
  });

  it("reads the calendar day of an instant in a given zone", () => {
    const instant = "2026-01-31T20:00:00Z"; // 1 Feb in Kuala Lumpur, 31 Jan in New York
    const kl = dayInZone(instant, "Asia/Kuala_Lumpur");
    const ny = dayInZone(instant, "America/New_York");
    expect([kl.getFullYear(), kl.getMonth(), kl.getDate()]).toEqual([2026, 1, 1]);
    expect([ny.getFullYear(), ny.getMonth(), ny.getDate()]).toEqual([2026, 0, 31]);
  });

  it("formats a schedule date in the rule's zone, and survives a bad zone", () => {
    expect(formatScheduleDate("2026-01-31T20:00:00Z", "Asia/Kuala_Lumpur", "en-US")).toBe("Feb 1, 2026");
    expect(formatScheduleDate("2026-01-31T20:00:00Z", "Not/AZone", "en-US")).toContain("2026");
  });

  it("labels the frequency, using 'every N' only for intervals above one", () => {
    const t = ((key: string, opts?: Record<string, unknown>) =>
      opts ? `${key}(${opts.count} ${String(opts.unit)})` : key) as unknown as TFunction;
    const monthly = "Monthly" as unknown as RecurrencePattern;
    expect(frequencyLabel(t, monthly, 1)).toBe("recurring.pattern.Monthly");
    expect(frequencyLabel(t, monthly, 3)).toBe("recurring.everyN(3 recurring.unit.Monthly)");
  });

  it("turns errors into messages", () => {
    expect(errorMessage(new Error("boom"))).toBe("boom");
    expect(errorMessage("plain")).toBe("plain");
  });
});
