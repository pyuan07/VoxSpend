import { useTranslation } from "react-i18next";
import { ArrowDownRight, ArrowUpRight, Scale } from "lucide-react";
import { Card, CardContent } from "@/components/ui/card";
import { ChangeLine } from "@/components/common/ChangeLine";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { CurrencyCodeType } from "@/types";

interface ReportTotalsProps {
  income: number;
  expenses: number;
  net: number;
  transactionCount: number;
  /** The period before; undefined when not known. */
  previous?: { totalIncome: number; totalExpenses: number; netIncome: number };
  currency: CurrencyCodeType;
}

export const ReportTotals = ({ income, expenses, net, transactionCount, previous, currency }: ReportTotalsProps) => {
  const { t } = useTranslation();

  const items = [
    { key: "income", label: t("reports.income"), value: income, previous: previous?.totalIncome, icon: ArrowUpRight, tone: "text-income", bg: "bg-income/10" },
    { key: "expense", label: t("reports.expenses"), value: expenses, previous: previous?.totalExpenses, lowerIsBetter: true, icon: ArrowDownRight, tone: "text-expense", bg: "bg-expense/10" },
    {
      key: "net",
      label: t("reports.net"),
      value: net,
      previous: previous?.netIncome,
      icon: Scale,
      tone: net < 0 ? "text-expense" : "text-income",
      bg: "bg-primary/10",
      hint: t("reports.transactionCount", { count: transactionCount }),
    },
  ];

  const [incomeItem, expenseItem, netItem] = items;

  return (
    <>
    {/* Phones: one card, net large with income and expenses under it (as on the dashboard) */}
    <Card className="sm:hidden">
      <CardContent className="p-4">
        <p className="text-sm text-muted-foreground">{netItem.label}</p>
        <p className={cn("truncate text-3xl font-semibold tabular-nums", netItem.tone)}>{formatCurrency(net, currency)}</p>
        <ChangeLine current={net} previous={netItem.previous} basis="previousPeriod" currency={currency} className="mb-1" />
        <p className="text-xs text-muted-foreground">{netItem.hint}</p>
        <dl className="mt-3 grid grid-cols-2 gap-3 border-t border-border pt-3">
          {[incomeItem, expenseItem].map(({ key, label, value, tone, previous: before, lowerIsBetter }) => (
            <div key={key} className="min-w-0">
              <dt className="text-xs text-muted-foreground">{label}</dt>
              <dd className={cn("truncate font-semibold tabular-nums", tone)}>{formatCurrency(value, currency)}</dd>
              <dd>
                <ChangeLine current={value} previous={before} basis="previousPeriod" currency={currency} lowerIsBetter={lowerIsBetter} />
              </dd>
            </div>
          ))}
        </dl>
      </CardContent>
    </Card>

    <div className="hidden gap-4 sm:grid sm:grid-cols-3">
      {items.map(({ key, label, value, icon: Icon, tone, bg, hint, previous: before, lowerIsBetter }) => (
        <Card key={key}>
          <CardContent className="flex items-center gap-3 p-4 sm:flex-col sm:items-start sm:gap-2 sm:p-5">
            <span className={cn("flex h-9 w-9 shrink-0 items-center justify-center rounded-full", bg, tone)}>
              <Icon className="h-5 w-5" aria-hidden="true" />
            </span>
            <div className="min-w-0 flex-1">
              <p className="text-sm text-muted-foreground">{label}</p>
              <p className={cn("truncate text-xl font-semibold tabular-nums sm:text-2xl", tone)}>
                {formatCurrency(value, currency)}
              </p>
              <ChangeLine current={value} previous={before} basis="previousPeriod" currency={currency} lowerIsBetter={lowerIsBetter} />
              {hint && <p className="text-xs text-muted-foreground">{hint}</p>}
            </div>
          </CardContent>
        </Card>
      ))}
    </div>
    </>
  );
};
