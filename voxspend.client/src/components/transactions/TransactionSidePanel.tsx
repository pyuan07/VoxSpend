import { useTranslation } from "react-i18next";
import { X } from "lucide-react";
import type { TransactionTotals } from "@/services/api/transactionService";
import { mergeCategoryTotals } from "@/lib/categoryTotals";
import { useRatesTo } from "@/hooks/useRatesTo";
import { useUserStore } from "@/stores/userStore";
import { nonEmptyTotals } from "@/lib/transactionFilterChips";
import { categoryDisplayName } from "@/lib/categoryName";
import { formatCurrency } from "@/lib/formatters";
import { CurrencyCodeType } from "@/types";
import { cn } from "@/lib/utils";

interface TransactionSidePanelProps {
  totals: TransactionTotals | null;
  /** Category ids the list is filtered to. */
  selectedCategoryIds: number[];
  /** Show only this category (or, if it's the only one shown, show all again). */
  onToggleCategory: (categoryId: number) => void;
}

/**
 * Wide screens only: a summary of what the list shows (count, spent, received) and its biggest
 * categories, each a one-click filter. Uses the empty space to the right of the list.
 */
export const TransactionSidePanel = ({ totals, selectedCategoryIds, onToggleCategory }: TransactionSidePanelProps) => {
  const { t } = useTranslation();
  const reportCurrency = useUserStore((state) => state.profile?.defaultCurrency);
  const rows = totals?.topCategories ?? [];
  const currencies = [...new Set(rows.map((r) => r.currency))];
  // One currency compares with itself: no rates needed
  const rates = useRatesTo(reportCurrency, currencies.length > 1 ? currencies : []);
  if (!totals) return null;
  const lines = nonEmptyTotals(totals);
  const categories = mergeCategoryTotals(rows, reportCurrency, rates);

  return (
    <div className="space-y-4">
      <section className="rounded-xl border border-border bg-card p-4 shadow-sm" aria-labelledby="side-summary">
        <h2 id="side-summary" className="text-sm font-medium text-muted-foreground">
          {t("ux.thisView")}
        </h2>
        <p className="mt-1 text-2xl font-semibold tabular-nums text-foreground">
          {t("ux.transactionCount", { count: totals.count })}
        </p>
        {lines.length > 0 && (
          <dl className="mt-3 space-y-1.5 border-t border-border pt-3 text-sm">
            {lines.map((line) => (
              <div key={line.currency} className="space-y-1">
                {line.expense > 0 && (
                  <div className="flex justify-between gap-3">
                    <dt className="text-muted-foreground">{t("ux.spent")}</dt>
                    <dd className="whitespace-nowrap font-semibold tabular-nums text-expense">
                      −{formatCurrency(line.expense, line.currency as CurrencyCodeType)}
                    </dd>
                  </div>
                )}
                {line.income > 0 && (
                  <div className="flex justify-between gap-3">
                    <dt className="text-muted-foreground">{t("ux.received")}</dt>
                    <dd className="whitespace-nowrap font-semibold tabular-nums text-income">
                      +{formatCurrency(line.income, line.currency as CurrencyCodeType)}
                    </dd>
                  </div>
                )}
              </div>
            ))}
          </dl>
        )}
      </section>

      {categories.length > 0 && (
        <section className="rounded-xl border border-border bg-card p-4 shadow-sm" aria-labelledby="side-categories">
          <h2 id="side-categories" className="mb-2 text-sm font-medium text-muted-foreground">
            {t("ux.topCategories")}
          </h2>
          <ul className="space-y-1">
            {categories.map((c) => {
              const selected = selectedCategoryIds.includes(c.categoryId);
              const name = categoryDisplayName(t, c.name);
              return (
                <li key={`${c.categoryId}-${c.type}`}>
                  <button
                    type="button"
                    onClick={() => onToggleCategory(c.categoryId)}
                    aria-pressed={selected}
                    title={selected ? t("ux.showAllCategories") : t("ux.showOnlyCategory", { name })}
                    className={cn(
                      "w-full rounded-md px-2 py-1.5 text-left text-sm transition-colors hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
                      selected && "bg-primary/10"
                    )}
                  >
                    <span className="flex items-start gap-2">
                      <span className="mt-[5px] h-2.5 w-2.5 shrink-0 rounded-full" style={{ backgroundColor: c.color || "#9ca3af" }} aria-hidden />
                      <span className="min-w-0 flex-1 truncate text-foreground">{name}</span>
                      <span className={cn("shrink-0 text-right tabular-nums", c.type === "Income" ? "text-income" : "text-foreground")}>
                        {c.amounts.map(({ currency, total }) => (
                          <span key={currency} className="block">
                            {c.type === "Income" ? "+" : ""}
                            {formatCurrency(total, currency as CurrencyCodeType)}
                          </span>
                        ))}
                      </span>
                      {selected && <X className="mt-0.5 h-3.5 w-3.5 shrink-0 text-muted-foreground" aria-hidden />}
                    </span>
                    {c.share !== null && (
                    <span className="mt-1 block h-1 overflow-hidden rounded-full bg-muted" aria-hidden>
                      <span
                        className={cn("block h-full rounded-full", c.type === "Income" ? "bg-income" : "bg-expense/70")}
                        style={{ width: `${Math.max(4, c.share * 100)}%` }}
                      />
                    </span>
                    )}
                  </button>
                </li>
              );
            })}
          </ul>
        </section>
      )}
    </div>
  );
};
