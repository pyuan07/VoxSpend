import { describe, expect, it } from "vitest";
import { formatCurrency } from "./formatters";
import { CurrencyCode } from "@/types";

describe("formatCurrency", () => {
  it("puts a real minus sign before the symbol", () => {
    expect(formatCurrency(-42, CurrencyCode.USD)).toBe("−$42.00");
    expect(formatCurrency(1234.5, CurrencyCode.USD)).toBe("$1,234.50");
  });

  it("has no sign for amounts that round to zero, and treats bad input as zero", () => {
    expect(formatCurrency(-0.001, CurrencyCode.USD)).toBe("$0.00");
    expect(formatCurrency(Number.NaN, CurrencyCode.USD)).toBe("$0.00");
  });

  it("can leave the symbol out", () => {
    expect(formatCurrency(-5, CurrencyCode.USD, false)).toBe("−5.00");
  });

  it("formats zero-decimal currencies without decimal places", () => {
    expect(formatCurrency(1500, CurrencyCode.JPY)).toBe("¥1,500");
    expect(formatCurrency(25000, CurrencyCode.KRW)).toBe("₩25,000");
    expect(formatCurrency(50000, CurrencyCode.VND)).toBe("₫50,000");
  });
});
