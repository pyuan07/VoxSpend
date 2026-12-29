import type { Category } from "@/types";
import { TransactionType } from "@/types";

/** Colour swatches for accounts, categories and tags (each has a `ux.colors.<hex>` name). */
export const SWATCH_COLORS: readonly string[] = [
  "#3B82F6",
  "#10B981",
  "#F59E0B",
  "#8B5CF6",
  "#EF4444",
  "#6366F1",
  "#EC4899",
  "#14B8A6",
  "#F97316",
  "#84CC16",
  "#6B7280",
  "#0EA5E9",
];

/** The kinds a user files a category under (transfers use a system category of their own). */
export type CategoryKind = TransactionType.Expense | TransactionType.Income;

export const NAME_MAX_LENGTH = 100;
export const DESCRIPTION_MAX_LENGTH = 200;

/** Transactions, recurring rules and budgets that use the category for the signed-in user. */
export const usageCount = (
  category: Pick<Category, "transactionCount" | "recurringTransactionCount" | "budgetCount">
): number =>
  (category.transactionCount ?? 0) + (category.recurringTransactionCount ?? 0) + (category.budgetCount ?? 0);

const matches = (category: Category, displayName: string, query: string): boolean =>
  !query ||
  displayName.toLowerCase().includes(query) ||
  category.name.toLowerCase().includes(query) ||
  (category.description ?? "").toLowerCase().includes(query);

export interface CategorySections {
  /** The user's own categories, which they can change. */
  own: Category[];
  /** Shared built-in categories, read-only. */
  builtIn: Category[];
}

/**
 * The categories of one kind that match the search, split into the user's own and the built-in ones,
 * each sorted by the name the user sees. `displayName` gives that name (built-ins are translated).
 */
export function categorySections(
  categories: readonly Category[],
  kind: CategoryKind,
  search: string,
  displayName: (category: Category) => string
): CategorySections {
  const query = search.trim().toLowerCase();
  const visible = categories
    .filter((c) => c.type === kind && matches(c, displayName(c), query))
    .map((c) => ({ category: c, label: displayName(c) }))
    .sort((a, b) => a.label.localeCompare(b.label))
    .map((x) => x.category);
  return {
    own: visible.filter((c) => !c.isSystem),
    builtIn: visible.filter((c) => c.isSystem),
  };
}

/** Most used first; categories used equally often keep their order (by name). */
export const mostUsedFirst = (categories: readonly Category[]): Category[] =>
  [...categories].sort((a, b) => usageCount(b) - usageCount(a));

/**
 * Where a deleted category's transactions may go: another category of the same kind, the user's own
 * first, then the built-in ones, each sorted by the name the user sees.
 */
export function moveTargets(
  categories: readonly Category[],
  deleting: Category,
  displayName: (category: Category) => string
): Category[] {
  const { own, builtIn } = categorySections(categories, deleting.type as CategoryKind, "", displayName);
  return [...own, ...builtIn].filter((c) => c.id !== deleting.id);
}

/** The built-in "Other …" category of the same kind, the usual place for a deleted category's rows. */
export function suggestedMoveTarget(targets: readonly Category[]): Category | undefined {
  return targets.find((c) => c.isSystem && /^other\b/i.test(c.name)) ?? targets[0];
}

/** True when another of the user's own categories already has this name (the API refuses duplicates). */
export function isDuplicateName(categories: readonly Category[], name: string, exceptId?: number): boolean {
  const wanted = name.trim().toLowerCase();
  return (
    wanted.length > 0 &&
    categories.some((c) => !c.isSystem && c.id !== exceptId && c.name.trim().toLowerCase() === wanted)
  );
}

/**
 * Colours for a category's icon tile: the icon in the category colour on a light tint of it.
 * Undefined for anything but #RRGGBB / #RGB, so the tile falls back to the muted theme colours.
 */
export function iconTileStyle(color?: string | null): { backgroundColor: string; color: string } | undefined {
  const match = /^#([0-9a-f]{3}|[0-9a-f]{6})$/i.exec(color?.trim() ?? "");
  if (!match) return undefined;
  const hex = match[1].length === 3 ? match[1].replace(/./g, (c) => c + c) : match[1];
  return { backgroundColor: `#${hex}26`, color: `#${hex}` };
}
