import type { TransactionFilter, TransactionType } from "@/types";
import type { TransactionTotals } from "@/services/api/transactionService";

/** One removable filter shown above the transaction list, so the user can see what they're looking at. */
export type FilterChip =
  | { kind: "date"; key: "date"; startDate?: string; endDate?: string }
  | { kind: "type"; key: "type"; type: TransactionType }
  | { kind: "account"; key: "account"; accountId: number }
  | { kind: "tag"; key: "tag"; tagId: number }
  | { kind: "category"; key: string; categoryId: number };

/** The list's active filters as chips: the date range, type, account and tag, then each category. Search shows in its own box. */
export function filterChips(filter: TransactionFilter): FilterChip[] {
  const chips: FilterChip[] = [];
  if (filter.startDate || filter.endDate) {
    chips.push({ kind: "date", key: "date", startDate: filter.startDate || undefined, endDate: filter.endDate || undefined });
  }
  if (filter.type !== undefined) chips.push({ kind: "type", key: "type", type: filter.type });
  if (filter.accountId !== undefined) chips.push({ kind: "account", key: "account", accountId: filter.accountId });
  if (filter.tagId !== undefined) chips.push({ kind: "tag", key: "tag", tagId: filter.tagId });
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
