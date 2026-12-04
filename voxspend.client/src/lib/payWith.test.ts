import { describe, expect, it } from "vitest";
import { PAY_WITH_TTL_MS, readPayWith, writePayWith } from "./payWith";

describe("pay-with memory", () => {
  const morning = new Date(2026, 11, 4, 9, 0);

  it("remembers the account for a few hours on the same day", () => {
    const saved = writePayWith(3, morning);
    expect(readPayWith(saved, new Date(2026, 11, 4, 12, 0))).toBe(3);
  });

  it("forgets it after the time limit or at the next day", () => {
    const saved = writePayWith(3, morning);
    expect(readPayWith(saved, new Date(morning.getTime() + PAY_WITH_TTL_MS))).toBeUndefined();
    const lateNight = writePayWith(3, new Date(2026, 11, 4, 23, 30));
    expect(readPayWith(lateNight, new Date(2026, 11, 5, 0, 30))).toBeUndefined();
  });

  it("ignores nothing, the old format, junk and clock skew", () => {
    expect(readPayWith(null)).toBeUndefined();
    expect(readPayWith("3")).toBeUndefined();
    expect(readPayWith("{not json")).toBeUndefined();
    expect(readPayWith(writePayWith(3, new Date(2026, 11, 4, 10, 0)), morning)).toBeUndefined();
  });
});
