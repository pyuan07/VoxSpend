import { describe, expect, it } from "vitest";
import { currencyForZone, currencyName, travelHint } from "./travelHint";

const accounts = [
  { id: 1, name: "Maybank", currency: "MYR", isDefault: true },
  { id: 2, name: "Cash JPY", currency: "JPY" },
  { id: 3, name: "Suica", currency: "JPY" },
];

describe("travelHint", () => {
  it("is quiet at home, in unknown zones, and when Pay with already fits", () => {
    expect(travelHint("Asia/Kuala_Lumpur", "MYR", "MYR", accounts)).toBeNull();
    expect(travelHint("Antarctica/Troll", "MYR", "MYR", accounts)).toBeNull();
    expect(travelHint(undefined, "MYR", "MYR", accounts)).toBeNull();
    expect(travelHint("Asia/Tokyo", "MYR", "JPY", accounts)).toBeNull();
  });

  it("offers an account in the local currency abroad", () => {
    expect(travelHint("Asia/Tokyo", "MYR", "MYR", accounts)).toEqual({
      kind: "switch", currency: "JPY", accountId: 2, accountName: "Cash JPY",
    });
  });

  it("suggests naming the currency when there is no such account", () => {
    expect(travelHint("Asia/Seoul", "MYR", "MYR", accounts)).toEqual({ kind: "say", currency: "KRW" });
  });

  it("maps zones and names currencies", () => {
    expect(currencyForZone("Europe/Paris")).toBe("EUR");
    expect(currencyName("JPY", "en")).toMatch(/yen/i);
    expect(currencyName("ZZZ", "not a locale!")).toBe("ZZZ");
  });
});
