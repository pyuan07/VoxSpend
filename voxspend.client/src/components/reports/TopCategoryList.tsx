import { useTranslation } from "react-i18next";
import { ChevronRight } from "lucide-react";
import { CategorySummary } from "@/services/api/analyticsService";
import { formatCurrency } from "@/lib/formatters";
import { CurrencyCodeType } from "@/types";
import { FALLBACK_CATEGORY_COLOR, useCategoryName } from "./hooks";

interface TopCategoryListProps {
  categories: CategorySummary[];
  currency: CurrencyCodeType;
  onSelect: (_categoryId: number) => void;
}

/** Expense categories, largest first; each row opens the transaction list filtered to that category. */
export const TopCategoryList = ({ categories, currency, onSelect }: TopCategoryListProps) => {
  const { t } = useTranslation();
  const categoryName = useCategoryName();

  return (
    <ul className="divide-y divide-border">
      {categories.map((category) => {
        const name = categoryName(category.categoryName);
        const color = category.categoryColor || FALLBACK_CATEGORY_COLOR;
        return (
          <li key={category.categoryId}>
            <button
              type="button"
              onClick={() => onSelect(category.categoryId)}
              aria-label={t("reports.viewTransactions", { category: name })}
              className="flex w-full items-center gap-3 rounded-md px-2 py-3 text-left transition-colors hover:bg-muted/60 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
            >
              <span className="h-3 w-3 shrink-0 rounded-full" style={{ backgroundColor: color }} aria-hidden="true" />
              <span className="min-w-0 flex-1">
                <span className="flex items-baseline justify-between gap-2">
                  <span className="truncate text-sm font-medium text-foreground">{name}</span>
                  <span className="shrink-0 text-sm font-semibold tabular-nums text-foreground">
                    {formatCurrency(category.totalAmount, currency)}
                  </span>
                </span>
                <span className="mt-1.5 flex items-center gap-2">
                  <span className="h-1.5 flex-1 overflow-hidden rounded-full bg-muted">
                    <span
                      className="block h-full rounded-full"
                      style={{ width: `${Math.min(category.percentage, 100)}%`, backgroundColor: color }}
                    />
                  </span>
                  <span className="shrink-0 whitespace-nowrap text-xs tabular-nums text-muted-foreground">
                    {category.percentage.toFixed(1)}% · {t("reports.transactionCount", { count: category.transactionCount })}
                  </span>
                </span>
              </span>
              <ChevronRight className="h-4 w-4 shrink-0 text-muted-foreground" aria-hidden="true" />
            </button>
          </li>
        );
      })}
    </ul>
  );
};
