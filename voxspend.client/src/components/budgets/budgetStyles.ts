import { useTranslation } from "react-i18next";
import type { BudgetState } from "@/services/api/budgetService";
import { categoryDisplayName } from "@/lib/categoryName";
import type { BudgetBadgeKind } from "@/lib/budgetPace";

/** Colour tokens per budget state: income (ok), warning (≥80%), expense (≥100%). */
export const budgetStateStyles: Record<BudgetState, { bar: string; text: string; badge: string }> = {
  ok: {
    bar: "bg-income",
    text: "text-income",
    badge: "border-income/30 bg-income/10 text-income",
  },
  warning: {
    // Fill in the bright surface tone; text stays in the darker, readable warning tone
    bar: "bg-warning-surface",
    text: "text-warning",
    badge: "border-warning-surface/40 bg-warning-surface/15 text-warning",
  },
  exceeded: {
    bar: "bg-expense",
    text: "text-expense",
    badge: "border-expense/30 bg-expense/10 text-expense",
  },
};

/** Badge colours: the states above, plus "ahead" (under the limit but spending faster than the month). */
export const budgetBadgeStyles: Record<BudgetBadgeKind, string> = {
  ok: budgetStateStyles.ok.badge,
  ahead: budgetStateStyles.warning.badge,
  warning: budgetStateStyles.warning.badge,
  exceeded: budgetStateStyles.exceeded.badge,
};

/** Translated display name for a (system) category, falling back to its stored name. */
export const useCategoryDisplayName = () => {
  const { t } = useTranslation();
  return (name?: string | null) => categoryDisplayName(t, name);
};
