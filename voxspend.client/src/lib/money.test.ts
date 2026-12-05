import { describe, expect, it } from "vitest";
import { AccountType } from "@/types";
import { accountTypeKey, amountSign, amountTone, isPositive, totalIn } from "./money";

describe("money helpers", () => {
  it("names every account type by its translation key", () => {
    expect(accountTypeKey(AccountType.Checking)).toBe("checking");
    expect(accountTypeKey(AccountType.CreditCard)).toBe("creditCard");
    expect(accountTypeKey(99 as AccountType)).toBe("other");
  });

  it("adds amounts in one currency, or gives up when a rate is missing", () => {
    const amounts = [
      { currency: "MYR", amount: 852.82 },
      { currency: "USD", amount: 100 },
      { currency: "JPY", amount: 0 },
    ];
    expect(totalIn(amounts, "MYR", { USD: 4.2 })).toBe(1272.82);
    expect(totalIn(amounts, "MYR", {})).toBeNull();
    expect(totalIn([], "MYR", {})).toBe(0);
  });

  it("signs and colours a total by direction", () => {
    expect(amountSign(5)).toBe("+");
    expect(amountSign(-5)).toBe("−");
    expect(amountSign(0)).toBe("");
    expect(amountTone(5)).toBe("text-income");
    expect(amountTone(-5)).toBe("text-expense");
    expect(amountTone(0)).toBe("text-muted-foreground");
  });

  it("treats only numbers above zero as positive", () => {
    expect(isPositive(0.01)).toBe(true);
    expect(isPositive(0)).toBe(false);
    expect(isPositive(-1)).toBe(false);
    expect(isPositive(Number.NaN)).toBe(false);
    expect(isPositive(undefined)).toBe(false);
    expect(isPositive(null)).toBe(false);
  });
});
