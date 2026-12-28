import { describe, expect, it } from "vitest";
import { mergeCategoryTotals } from "./categoryTotals";

const row = (categoryId: number, currency: string, total: number, type: "Expense" | "Income" = "Expense") => ({
  categoryId,
  name: `c${categoryId}`,
  currency,
  type,
  total,
  count: 1,
});

describe("mergeCategoryTotals", () => {
  it("lists a category once, and sizes bars after converting", () => {
    const merged = mergeCategoryTotals(
      [row(1, "MYR", 100), row(2, "USD", 50), row(1, "USD", 15), row(3, "USD", 900, "Income")],
      "USD",
      { MYR: 0.25 }
    );
    expect(merged.map((c) => c.categoryId)).toEqual([2, 1, 3]);
    expect(merged[1].amounts).toEqual([
      { currency: "MYR", total: 100 },
      { currency: "USD", total: 15 },
    ]);
    // Income has its own scale, so a salary doesn't flatten every expense
    expect(merged.map((c) => c.share)).toEqual([1, 0.8, 1]);
  });

  it("draws no bars when a rate is missing", () => {
    const merged = mergeCategoryTotals([row(1, "MYR", 100), row(2, "USD", 50)], "USD", {});
    expect(merged.map((c) => c.share)).toEqual([null, null]);
  });

  it("needs no rate for a single currency, and keeps the largest few", () => {
    const merged = mergeCategoryTotals([row(1, "MYR", 10), row(2, "MYR", 40), row(3, "MYR", 20)], "USD", {}, 2);
    expect(merged.map((c) => [c.categoryId, c.share])).toEqual([
      [2, 1],
      [3, 0.5],
    ]);
  });
});
