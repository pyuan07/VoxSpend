import { formatCurrency } from "@/lib/formatters";
import { ArrowDownIcon, ArrowUpIcon } from "@heroicons/react/24/solid";
import { CurrencyCodeType, CurrencyCode } from "@/types";

interface TransactionSummaryProps {
  title: string;
  amount: number;
  change: number;
  period: string;
  currency?: CurrencyCodeType;
  metricType?: 'expense' | 'income' | 'net'; // Add metric type for proper color logic
}

const TransactionSummary = ({
  title,
  amount,
  change,
  period,
  currency = CurrencyCode.USD,
  metricType = 'income', // Default to income behavior (positive = good)
}: TransactionSummaryProps) => {
  // Format percentage to 1 decimal place - handle undefined/null values
  const formattedChange = Number((change || 0).toFixed(1));
  
  // Determine if the change is "good" based on metric type
  const isGood = metricType === 'expense' 
    ? change <= 0  // For expenses: decrease = good (green), increase = bad (red)
    : change >= 0; // For income/net: increase = good (green), decrease = bad (red)
  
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
                isGood ? "text-green-600 dark:text-green-400" : "text-red-600 dark:text-red-400"
              }`}
            >
              {change > 0 ? "+" : ""}
              {formattedChange}%
            </span>
            <span className="ml-1 text-sm text-muted-foreground">from {period}</span>
          </p>
        </div>
      </div>
      <div className={`px-5 py-3 ${
        isGood 
          ? "bg-green-50 dark:bg-green-950/20" 
          : "bg-red-50 dark:bg-red-950/20"
      }`}>
        <div className="text-sm">
          <div className="flex items-center">
            {change > 0 ? (
              <ArrowUpIcon className={`flex-shrink-0 h-4 w-4 ${
                isGood ? "text-green-500 dark:text-green-400" : "text-red-500 dark:text-red-400"
              }`} />
            ) : (
              <ArrowDownIcon className={`flex-shrink-0 h-4 w-4 ${
                isGood ? "text-green-500 dark:text-green-400" : "text-red-500 dark:text-red-400"
              }`} />
            )}
            <span
              className={`ml-1 font-medium ${
                isGood 
                  ? "text-green-600 dark:text-green-400" 
                  : "text-red-600 dark:text-red-400"
              }`}
            >
              {Math.abs(formattedChange)}% {change > 0 ? "increase" : "decrease"}
            </span>
          </div>
        </div>
      </div>
    </div>
  );
};

export default TransactionSummary;