import { describe, expect, it } from "vitest";
import { filterChips, nonEmptyTotals } from "./transactionFilterChips";

describe("filterChips", () => {
  it("is empty without filters", () => {
    expect(filterChips({})).toEqual([]);
    expect(filterChips({ startDate: "", endDate: "", categoryIds: [] })).toEqual([]);
  });

  it("lists the date range, then each category", () => {
    expect(filterChips({ startDate: "2026-03-01", categoryIds: [4, 9] })).toEqual([
      { kind: "date", key: "date", startDate: "2026-03-01", endDate: undefined },
      { kind: "category", key: "category-4", categoryId: 4 },
      { kind: "category", key: "category-9", categoryId: 9 },
    ]);
  });
});

describe("nonEmptyTotals", () => {
  it("drops empty currencies and puts the biggest spend first", () => {
    expect(nonEmptyTotals(null)).toEqual([]);
    expect(
      nonEmptyTotals({
        count: 3,
        byCurrency: [
          { currency: "EUR", income: 0, expense: 5 },
          { currency: "JPY", income: 0, expense: 0 },
          { currency: "USD", income: 100, expense: 20 },
        ],
      }).map((c) => c.currency)
    ).toEqual(["USD", "EUR"]);
  });
});
