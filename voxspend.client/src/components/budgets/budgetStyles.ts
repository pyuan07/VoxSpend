import { useTranslation } from "react-i18next";
import type { BudgetState } from "@/services/api/budgetService";

/** Colour tokens per budget state: income (ok), warning (≥80%), expense (≥100%). */
export const budgetStateStyles: Record<BudgetState, { bar: string; text: string; badge: string }> = {
  ok: {
    bar: "bg-income",
    text: "text-income",
    badge: "border-income/30 bg-income/10 text-income",
  },
  warning: {
    bar: "bg-warning",
    text: "text-warning",
    badge: "border-warning/30 bg-warning/10 text-warning",
  },
  exceeded: {
    bar: "bg-expense",
    text: "text-expense",
    badge: "border-expense/30 bg-expense/10 text-expense",
  },
};

/** Translated display name for a (system) category, falling back to its stored name. */
export const useCategoryDisplayName = () => {
  const { t } = useTranslation();
  return (name?: string | null) => {
    if (!name) return "";
    const key = name.toLowerCase().replace(/&/g, "and").replace(/[^a-z0-9]/g, "");
    return t(`categoryNames.${key}`, { defaultValue: name });
  };
};
