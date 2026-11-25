import { useTranslation } from "react-i18next";
import { ArrowDownRight, ArrowUpRight, Scale } from "lucide-react";
import { Card, CardContent } from "@/components/ui/card";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { CurrencyCodeType } from "@/types";

interface ReportTotalsProps {
  income: number;
  expenses: number;
  net: number;
  transactionCount: number;
  currency: CurrencyCodeType;
}

export const ReportTotals = ({ income, expenses, net, transactionCount, currency }: ReportTotalsProps) => {
  const { t } = useTranslation();

  const items = [
    { key: "income", label: t("reports.income"), value: income, icon: ArrowUpRight, tone: "text-income", bg: "bg-income/10" },
    { key: "expense", label: t("reports.expenses"), value: expenses, icon: ArrowDownRight, tone: "text-expense", bg: "bg-expense/10" },
    {
      key: "net",
      label: t("reports.net"),
      value: net,
      icon: Scale,
      tone: net < 0 ? "text-expense" : "text-income",
      bg: "bg-primary/10",
      hint: t("reports.transactionCount", { count: transactionCount }),
    },
  ];

  return (
    <div className="grid grid-cols-1 gap-3 sm:grid-cols-3 sm:gap-4">
      {items.map(({ key, label, value, icon: Icon, tone, bg, hint }) => (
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
              {hint && <p className="text-xs text-muted-foreground">{hint}</p>}
            </div>
          </CardContent>
        </Card>
      ))}
    </div>
  );
};
