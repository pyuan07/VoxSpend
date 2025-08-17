import React from "react";
import { Button } from "@/components/ui/button";
import { Loader2Icon } from "lucide-react";
import { formatCurrency } from "@/lib/formatters";
import { CurrencyCodeType } from "../../../types";
import { getCurrencySymbol } from "../../../types/currency";
import { useTranslation } from "react-i18next";

// Add CSS for safe area support if not already added

export interface CurrencyTotal {
  currency: CurrencyCodeType;
  amount: number;
}

interface TransactionFooterProps {
  pendingTransactionsCount: number;
  currencyTotals: CurrencyTotal[];
  onCancel: () => void;
  onSubmit: () => void;
  isSubmitting: boolean;
  isEditing: boolean;
}

const TransactionFooter: React.FC<TransactionFooterProps> = ({
  pendingTransactionsCount,
  currencyTotals,
  onCancel,
  onSubmit,
  isSubmitting,
  isEditing,
}) => {
  const { t } = useTranslation();
  const isSubmitDisabled = pendingTransactionsCount === 0 || isSubmitting || isEditing;

  return (
    <div className="bg-card border-t border-border px-4 sm:px-6 py-4 sm:py-5 pb-6 sm:pb-8 mt-auto safe-area-bottom rounded-b-2xl sm:rounded-b-lg">
      {/* Summary info - stack on mobile */}
      <div className="flex flex-col sm:flex-row sm:justify-between sm:items-center mb-3 space-y-1 sm:space-y-0">
        <div className="text-sm font-medium text-foreground">
          <span className="text-muted-foreground">{t('pending')}:</span> {pendingTransactionsCount} {pendingTransactionsCount === 1 ? t('transaction') : t('transactions')}
        </div>
        {pendingTransactionsCount > 0 && currencyTotals.length > 0 && (
          <div className="text-sm font-medium text-foreground">
            {currencyTotals.length === 1 ? (
              <div className="flex items-center gap-2">
                <span className="text-muted-foreground">{t('total')}:</span>
                <span className={`font-semibold ${currencyTotals[0].amount >= 0 ? "text-green-600 dark:text-green-400" : "text-red-600 dark:text-red-400"}`}>
                  {currencyTotals[0].amount >= 0 ? '+' : '-'}{getCurrencySymbol(currencyTotals[0].currency)}{Math.abs(currencyTotals[0].amount).toFixed(2)} {currencyTotals[0].currency}
                </span>
              </div>
            ) : (
              <div className="flex flex-col items-end">
                <span className="text-muted-foreground mb-1">{t('total')}:</span>
                <div className="space-y-0.5">
                  {currencyTotals.map((total) => (
                    <div key={total.currency} className="text-right">
                      <span className={`font-semibold ${total.amount >= 0 ? "text-green-600 dark:text-green-400" : "text-red-600 dark:text-red-400"}`}>
                        {total.amount >= 0 ? '+' : '-'}{getCurrencySymbol(total.currency)}{Math.abs(total.amount).toFixed(2)} {total.currency}
                      </span>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>
        )}
      </div>
      
      {/* Action buttons */}
      <div className="grid grid-cols-2 gap-3">
        <Button 
          type="button" 
          variant="outline" 
          onClick={onCancel} 
          className="h-11 sm:h-10 text-base sm:text-sm font-medium border-2 active:scale-[0.98] transition-transform"
        >
          {t('cancel')}
        </Button>

        <Button 
          type="button" 
          onClick={onSubmit}
          disabled={isSubmitDisabled} 
          className="h-11 sm:h-10 text-base sm:text-sm font-medium bg-green-600 hover:bg-green-700 dark:bg-green-600 dark:hover:bg-green-700 disabled:bg-muted disabled:text-muted-foreground active:scale-[0.98] transition-transform shadow-sm"
        >
          {isSubmitting && (
            <Loader2Icon className="mr-2 h-4 w-4 animate-spin" />
          )}
          <span className="truncate">
            {t('submitAll')} ({pendingTransactionsCount})
          </span>
        </Button>
      </div>
    </div>
  );
};

export default TransactionFooter; 