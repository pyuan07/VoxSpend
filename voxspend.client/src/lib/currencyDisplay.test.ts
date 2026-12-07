import { describe, expect, it } from "vitest";
import { formatCrossCurrencyDisplay, formatSingleCurrency } from "./currencyDisplay";
import { currencyPrefix, formatCurrency } from "./formatters";
import { CurrencyCode } from "@/types";

describe("currency prefixes", () => {
  it("uses the symbol, except a bare $ that isn't USD", () => {
    expect(currencyPrefix(CurrencyCode.USD)).toBe("$");
    expect(currencyPrefix(CurrencyCode.HKD)).toBe("HK$");
    expect(currencyPrefix(CurrencyCode.ARS)).toBe("ARS ");
    expect(formatCurrency(-1200, CurrencyCode.ARS)).toBe("−ARS 1,200.00");
  });
});

describe("formatCrossCurrencyDisplay", () => {
  it("formats list amounts like the totals", () => {
    expect(formatCrossCurrencyDisplay(42, "USD").primary).toBe("$42.00");
    expect(formatSingleCurrency(5, "USD")).toBe("$5.00");
  });

  it("adds the account-currency amount for converted transactions", () => {
    const compact = formatCrossCurrencyDisplay(300, "TWD", 10, "SGD", 30, { compact: true });
    expect(compact.secondary).toBe(`${currencyPrefix(CurrencyCode.SGD)}10.00`);
    const full = formatCrossCurrencyDisplay(300, "TWD", 10, "SGD", 30, { showExchangeRate: true });
    expect(full.secondary).toContain("from SGD Account");
    expect(full.rate).toBe("Rate: 1 SGD = 30.0000 TWD");
  });

  it("sanitizes NaN, null, and undefined numeric inputs", () => {
    const result = formatCrossCurrencyDisplay(Number.NaN, "USD", null, "SGD", undefined);
    expect(result.primary).toBe("$0.00");
    expect(result.secondary).toBeUndefined();
    expect(result.rate).toBeUndefined();
  });
});
