import { ArrowDown, ArrowUp, Minus } from "lucide-react";
import { useTranslation } from "react-i18next";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { CurrencyCodeType, CurrencyCode } from "@/types";

interface TransactionSummaryProps {
  title: string;
  amount: number;
  /** Percentage change from the previous month. */
  change: number;
  currency?: CurrencyCodeType;
  /** For expenses a decrease is good (green); for income and net an increase is. */
  metricType?: "expense" | "income" | "net";
}

const TransactionSummary = ({
  title,
  amount,
  change,
  currency = CurrencyCode.USD,
  metricType = "income",
}: TransactionSummaryProps) => {
  const { t } = useTranslation();
  const rounded = Number((change || 0).toFixed(1));
  const flat = rounded === 0;
  const isGood = metricType === "expense" ? rounded < 0 : rounded > 0;

  const Icon = flat ? Minus : rounded > 0 ? ArrowUp : ArrowDown;
  const tone = flat ? "bg-muted text-muted-foreground" : isGood ? "bg-success/10 text-success" : "bg-destructive/10 text-destructive";

  return (
    <div className="rounded-xl border border-border bg-card p-4 shadow-sm sm:p-5">
      <p className="text-sm font-medium text-muted-foreground">{title}</p>
      <p
        className={cn(
          "mt-1 text-2xl font-semibold tabular-nums sm:text-3xl",
          metricType === "net" && amount < 0 ? "text-expense" : "text-foreground"
        )}
      >
        {formatCurrency(amount, currency)}
      </p>
      <p className="mt-2 flex flex-wrap items-center gap-x-1.5 gap-y-1 text-sm">
        <span className={cn("inline-flex items-center gap-0.5 rounded-full px-2 py-0.5 font-medium tabular-nums", tone)}>
          <Icon className="h-3.5 w-3.5" aria-hidden />
          {flat ? "0%" : `${Math.abs(rounded)}%`}
        </span>
        <span className="text-muted-foreground">
          {flat ? t("dashboardSummary.noChange") : t("dashboardSummary.vsLastMonth")}
        </span>
      </p>
    </div>
  );
};

export default TransactionSummary;
