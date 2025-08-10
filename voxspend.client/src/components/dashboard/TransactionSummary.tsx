import { formatCurrency } from "@/lib/formatters";
import { ArrowDownIcon, ArrowUpIcon } from "@heroicons/react/24/solid";
import { CurrencyCodeType } from "@/types";

interface TransactionSummaryProps {
  title: string;
  amount: number;
  change: number;
  period: string;
  currency?: CurrencyCodeType;
}

const TransactionSummary = ({
  title,
  amount,
  change,
  period,
  currency = "USD",
}: TransactionSummaryProps) => {
  const isPositive = change >= 0;
  const formattedAmount = formatCurrency(amount, currency);

  return (
    <div className="bg-card border border-border overflow-hidden shadow rounded-lg">
      <div className="p-5">
        <div className="flex items-center">
          <div className="flex-shrink-0">
            <span className="text-xl font-medium text-foreground">{title}</span>
          </div>
        </div>
        <div className="mt-3">
          <p className="text-3xl font-semibold text-foreground">
            {formattedAmount}
          </p>
          <p className="mt-1 flex items-baseline">
            <span
              className={`text-sm font-semibold ${
                isPositive ? "text-green-600 dark:text-green-400" : "text-red-600 dark:text-red-400"
              }`}
            >
              {isPositive ? "+" : ""}
              {change}%
            </span>
            <span className="ml-1 text-sm text-muted-foreground">from {period}</span>
          </p>
        </div>
      </div>
      <div className={`px-5 py-3 ${
        isPositive 
          ? "bg-green-50 dark:bg-green-950/20" 
          : "bg-red-50 dark:bg-red-950/20"
      }`}>
        <div className="text-sm">
          <div className="flex items-center">
            {isPositive ? (
              <ArrowUpIcon className="flex-shrink-0 h-4 w-4 text-green-500 dark:text-green-400" />
            ) : (
              <ArrowDownIcon className="flex-shrink-0 h-4 w-4 text-red-500 dark:text-red-400" />
            )}
            <span
              className={`ml-1 font-medium ${
                isPositive 
                  ? "text-green-600 dark:text-green-400" 
                  : "text-red-600 dark:text-red-400"
              }`}
            >
              {Math.abs(change)}% {isPositive ? "increase" : "decrease"}
            </span>
          </div>
        </div>
      </div>
    </div>
  );
};

export default TransactionSummary;