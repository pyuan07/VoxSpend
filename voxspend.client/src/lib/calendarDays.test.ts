import { describe, expect, it } from "vitest";
import { Transaction, TransactionType } from "@/types";
import { groupCalendarDays } from "./calendarDays";

const tx = (id: number, amount: number, currency: string, type = TransactionType.Expense, day = "2026-03-05") =>
  ({ id, amount, currency, type, transactionDate: `${day}T00:00:00Z` }) as Transaction;

describe("groupCalendarDays", () => {
  it("adds up a day's currencies at that day's rate", () => {
    const { days, converted, missingRates } = groupCalendarDays(
      [tx(1, 10, "USD"), tx(2, 100, "MYR"), tx(3, 40, "MYR", TransactionType.Income, "2026-03-06")],
      "USD",
      [
        { date: "2026-03-05", currency: "MYR", rate: 0.25 },
        { date: "2026-03-06", currency: "MYR", rate: 0.2 },
      ]
    );
    expect(days.get("2026-03-05")).toMatchObject({ expense: 35, income: 0 });
    expect(days.get("2026-03-06")).toMatchObject({ expense: 0, income: 8 });
    expect([converted, missingRates]).toEqual([true, false]);
  });

  it("lists what it can't convert without counting it, and ignores transfers", () => {
    const { days, converted, missingRates } = groupCalendarDays(
      [tx(1, 100, "MYR"), tx(2, 5, "JPY", TransactionType.TransferOut, "2026-03-06")],
      "USD",
      []
    );
    expect(days.get("2026-03-05")).toMatchObject({ expense: 0, missingRate: true, transactions: [{ id: 1 }] });
    expect(days.get("2026-03-06")).toMatchObject({ missingRate: false, transactions: [{ id: 2 }] });
    expect([converted, missingRates]).toEqual([false, true]);
  });
});
