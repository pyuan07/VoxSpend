import { useTranslation } from "react-i18next";
import { ChangeLine } from "@/components/common/ChangeLine";
import type { ChangeBasis } from "@/lib/amountChange";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { CurrencyCodeType } from "@/types";

interface Metric {
  amount: number;
  /** The figure of the month before; undefined when not known. */
  previous?: number;
}

interface MonthSummaryCardProps {
  expense: Metric;
  income: Metric;
  net: Metric;
  basis: ChangeBasis;
  currency: CurrencyCodeType;
}

/**
 * Phones: the month's three figures in one card (net large, spending and income below) instead of
 * three stacked cards, so the recent transactions are visible without scrolling.
 */
export const MonthSummaryCard = ({ expense, income, net, basis, currency }: MonthSummaryCardProps) => {
  const { t } = useTranslation();
  return (
    <section className="rounded-xl border border-border bg-card p-4 shadow-sm" aria-label={t("dashboardSummary.netIncome")}>
      <p className="text-sm font-medium text-muted-foreground">{t("dashboardSummary.netIncome")}</p>
      <p className={cn("mt-0.5 truncate text-3xl font-semibold tabular-nums", net.amount < 0 ? "text-expense" : "text-foreground")}>
        {formatCurrency(net.amount, currency)}
      </p>
      <ChangeLine current={net.amount} previous={net.previous} basis={basis} currency={currency} className="mt-1" />
      <dl className="mt-4 grid grid-cols-2 gap-3 border-t border-border pt-3">
        <div className="min-w-0">
          <dt className="text-xs text-muted-foreground">{t("totalExpense")}</dt>
          <dd className="mt-0.5">
            <span className="block truncate font-semibold tabular-nums text-expense">{formatCurrency(expense.amount, currency)}</span>
            <ChangeLine current={expense.amount} previous={expense.previous} basis={basis} currency={currency} lowerIsBetter className="mt-0.5" />
          </dd>
        </div>
        <div className="min-w-0">
          <dt className="text-xs text-muted-foreground">{t("totalIncome")}</dt>
          <dd className="mt-0.5">
            <span className="block truncate font-semibold tabular-nums text-income">{formatCurrency(income.amount, currency)}</span>
            <ChangeLine current={income.amount} previous={income.previous} basis={basis} currency={currency} className="mt-0.5" />
          </dd>
        </div>
      </dl>
    </section>
  );
};
