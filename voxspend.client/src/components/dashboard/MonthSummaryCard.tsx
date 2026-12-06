import { ArrowDown, ArrowUp, Minus } from "lucide-react";
import { useTranslation } from "react-i18next";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { CurrencyCodeType } from "@/types";

interface Metric {
  amount: number;
  /** Percentage change from the previous month. */
  change: number;
}

interface MonthSummaryCardProps {
  expense: Metric;
  income: Metric;
  net: Metric;
  currency: CurrencyCodeType;
}

/** A small "vs last month" chip: green when the change is good for this metric (less spending, more income). */
const Change = ({ change, lowerIsBetter = false }: Readonly<{ change: number; lowerIsBetter?: boolean }>) => {
  const { t } = useTranslation();
  const rounded = Number((change || 0).toFixed(1));
  const flat = rounded === 0;
  const good = lowerIsBetter ? rounded < 0 : rounded > 0;
  let Icon = rounded > 0 ? ArrowUp : ArrowDown;
  let tone = good ? "bg-success/10 text-success" : "bg-destructive/10 text-destructive";
  if (flat) {
    Icon = Minus;
    tone = "bg-muted text-muted-foreground";
  }
  return (
    <span
      className={cn("inline-flex items-center gap-0.5 rounded-full px-1.5 py-0.5 text-xs font-medium tabular-nums", tone)}
      title={t("dashboardSummary.vsLastMonth")}
    >
      <Icon className="h-3 w-3" aria-hidden />
      {flat ? "0%" : `${Math.abs(rounded)}%`}
      <span className="sr-only"> {t("dashboardSummary.vsLastMonth")}</span>
    </span>
  );
};

/**
 * Phones: the month's three figures in one card (net large, spending and income below) instead of
 * three stacked cards, so the recent transactions are visible without scrolling.
 */
export const MonthSummaryCard = ({ expense, income, net, currency }: MonthSummaryCardProps) => {
  const { t } = useTranslation();
  return (
    <section className="rounded-xl border border-border bg-card p-4 shadow-sm" aria-label={t("dashboardSummary.netIncome")}>
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="text-sm font-medium text-muted-foreground">{t("dashboardSummary.netIncome")}</p>
          <p className={cn("mt-0.5 truncate text-3xl font-semibold tabular-nums", net.amount < 0 ? "text-expense" : "text-foreground")}>
            {formatCurrency(net.amount, currency)}
          </p>
        </div>
        <Change change={net.change} />
      </div>
      <dl className="mt-4 grid grid-cols-2 gap-3 border-t border-border pt-3">
        <div className="min-w-0">
          <dt className="text-xs text-muted-foreground">{t("totalExpense")}</dt>
          <dd className="mt-0.5 flex flex-wrap items-center gap-1.5">
            <span className="truncate font-semibold tabular-nums text-expense">{formatCurrency(expense.amount, currency)}</span>
            <Change change={expense.change} lowerIsBetter />
          </dd>
        </div>
        <div className="min-w-0">
          <dt className="text-xs text-muted-foreground">{t("totalIncome")}</dt>
          <dd className="mt-0.5 flex flex-wrap items-center gap-1.5">
            <span className="truncate font-semibold tabular-nums text-income">{formatCurrency(income.amount, currency)}</span>
            <Change change={income.change} />
          </dd>
        </div>
      </dl>
    </section>
  );
};
