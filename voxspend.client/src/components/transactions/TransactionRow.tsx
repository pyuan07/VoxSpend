import { useTranslation } from "react-i18next";
import { Transaction, TransactionType } from "@/types";
import { renderIcon } from "@/lib/iconRenderer";
import { categoryDisplayName } from "@/lib/categoryName";
import { formatCrossCurrencyDisplay } from "@/lib/currencyDisplay";
import { formatDate } from "@/lib/dateLocale";
import { TagList } from "@/components/ui/tag-badge";
import { cn } from "@/lib/utils";

interface TransactionRowProps {
  transaction: Transaction;
  onClick: (transaction: Transaction) => void;
  /** Show the date in the second line (lists that aren't already grouped by day). */
  showDate?: boolean;
}

/**
 * One transaction as a compact, tappable list row: category icon, description, category and
 * tags, and the signed amount. Put rows in a `<ul className="divide-y">` inside a card.
 */
export const TransactionRow = ({ transaction, onClick, showDate = false }: TransactionRowProps) => {
  const { t } = useTranslation();
  const isTransfer =
    transaction.type === TransactionType.TransferOut || transaction.type === TransactionType.TransferIn;
  const isOutflow = transaction.type === TransactionType.Expense || transaction.type === TransactionType.TransferOut;

  const display = formatCrossCurrencyDisplay(
    transaction.amount,
    transaction.currency,
    transaction.originalAmount,
    transaction.originalCurrency,
    transaction.exchangeRate,
    { compact: true, showAccountInfo: false }
  );

  const meta = [
    isTransfer ? t("transfer") : categoryDisplayName(t, transaction.categoryName),
    showDate ? formatDate(transaction.transactionDate, { month: "short", day: "numeric" }) : null,
  ]
    .filter(Boolean)
    .join(" · ");

  return (
    <li>
      <button
        type="button"
        onClick={() => onClick(transaction)}
        className="flex w-full items-center gap-3 px-4 py-3 text-left transition-colors hover:bg-muted/50 focus-visible:bg-muted/50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-ring"
      >
        <span
          className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full text-white"
          style={{ backgroundColor: transaction.categoryColor || "#9ca3af" }}
          aria-hidden
        >
          {renderIcon(transaction.categoryIcon, transaction.type, "h-4 w-4 text-white")}
        </span>

        <span className="min-w-0 flex-1">
          <span className="block truncate text-sm font-medium text-foreground">{transaction.description}</span>
          <span className="mt-0.5 flex min-w-0 items-center gap-2">
            <span className="truncate text-xs text-muted-foreground">{meta}</span>
            {transaction.tags && transaction.tags.length > 0 && (
              <TagList tags={transaction.tags} maxVisible={2} size="sm" showIcon={false} className="flex-nowrap" />
            )}
          </span>
          {transaction.notes && (
            <span className="mt-0.5 block truncate text-xs text-muted-foreground">{transaction.notes}</span>
          )}
        </span>

        <span className="shrink-0 text-right">
          <span
            className={cn(
              "block whitespace-nowrap text-sm font-semibold tabular-nums",
              isTransfer ? "text-transfer" : isOutflow ? "text-expense" : "text-income"
            )}
          >
            {isOutflow ? "−" : "+"}
            {display.primary}
          </span>
          {display.secondary && (
            <span className="block whitespace-nowrap text-xs text-muted-foreground">{display.secondary}</span>
          )}
        </span>
      </button>
    </li>
  );
};
