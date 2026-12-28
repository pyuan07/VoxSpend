import { ChangeLine } from "@/components/common/ChangeLine";
import type { ChangeBasis } from "@/lib/amountChange";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { CurrencyCodeType, CurrencyCode } from "@/types";

interface TransactionSummaryProps {
  title: string;
  amount: number;
  /** The figure of the month before; undefined when not known. */
  previous?: number;
  basis: ChangeBasis;
  currency?: CurrencyCodeType;
  /** For expenses a decrease is good (green); for income and net an increase is. */
  metricType?: "expense" | "income" | "net";
}

const TransactionSummary = ({
  title,
  amount,
  previous,
  basis,
  currency = CurrencyCode.USD,
  metricType = "income",
}: TransactionSummaryProps) => (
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
    <ChangeLine
      current={amount}
      previous={previous}
      basis={basis}
      currency={currency}
      lowerIsBetter={metricType === "expense"}
      className="mt-2 text-sm"
    />
  </div>
);

export default TransactionSummary;
