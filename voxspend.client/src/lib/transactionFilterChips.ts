import type { TransactionFilter } from "@/types";
import type { TransactionTotals } from "@/services/api/transactionService";

/** One removable filter shown above the transaction list, so the user can see what they're looking at. */
export type FilterChip =
  | { kind: "date"; key: "date"; startDate?: string; endDate?: string }
  | { kind: "category"; key: string; categoryId: number };

/** The list's active filters as chips: the date range first, then each category. Search shows in its own box. */
export function filterChips(filter: TransactionFilter): FilterChip[] {
  const chips: FilterChip[] = [];
  if (filter.startDate || filter.endDate) {
    chips.push({ kind: "date", key: "date", startDate: filter.startDate || undefined, endDate: filter.endDate || undefined });
  }
  for (const id of filter.categoryIds ?? []) chips.push({ kind: "category", key: `category-${id}`, categoryId: id });
  return chips;
}

/** Totals with something to show, largest spend first. */
export function nonEmptyTotals(totals: TransactionTotals | null | undefined) {
  if (!totals) return [];
  return totals.byCurrency
    .filter((c) => c.income !== 0 || c.expense !== 0)
    .sort((a, b) => b.expense - a.expense);
}
