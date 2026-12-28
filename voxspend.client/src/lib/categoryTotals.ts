import type { TransactionTotals } from "@/services/api/transactionService";

type Row = NonNullable<TransactionTotals["topCategories"]>[number];

export interface CategoryTotal extends Pick<Row, "categoryId" | "name" | "color" | "type"> {
  /** What was paid, per currency, largest first. */
  amounts: { currency: string; total: number }[];
  /** Length of the bar: share of the largest category of the same type, 0–1. Null when a rate is missing. */
  share: number | null;
}

/**
 * One entry per category (the API sends one row per currency), expenses before income, largest first.
 * Categories are compared in the target currency; without a rate for all of them, no shares are given,
 * because RM and $ amounts can't be drawn on one scale.
 */
export function mergeCategoryTotals(
  rows: readonly Row[],
  target: string | undefined,
  rates: Record<string, number | undefined>,
  limit = 8
): CategoryTotal[] {
  const single = new Set(rows.map((r) => r.currency)).size <= 1;
  const rateOf = (currency: string) => (single || currency === target ? 1 : rates[currency]);
  const comparable = rows.every((r) => !!rateOf(r.currency));

  const groups = new Map<string, { entry: CategoryTotal; weight: number }>();
  for (const row of rows) {
    const key = `${row.type}-${row.categoryId}`;
    const group = groups.get(key) ?? {
      entry: { categoryId: row.categoryId, name: row.name, color: row.color, type: row.type, amounts: [], share: null },
      weight: 0,
    };
    group.entry.amounts.push({ currency: row.currency, total: row.total });
    group.weight += row.total * (rateOf(row.currency) ?? 1);
    groups.set(key, group);
  }

  const sorted = [...groups.values()].sort(
    (a, b) => Number(a.entry.type === "Income") - Number(b.entry.type === "Income") || b.weight - a.weight
  );
  const largest = (type: Row["type"]) => Math.max(0, ...sorted.filter((g) => g.entry.type === type).map((g) => g.weight));
  return sorted.slice(0, limit).map(({ entry, weight }) => ({
    ...entry,
    amounts: [...entry.amounts].sort((a, b) => b.total - a.total),
    share: comparable && weight > 0 ? weight / largest(entry.type) : null,
  }));
}
