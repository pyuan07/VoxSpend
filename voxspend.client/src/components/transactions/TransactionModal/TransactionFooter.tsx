import React from "react";
import { Button } from "@/components/ui/button";
import { Loader2Icon } from "lucide-react";
import { formatCurrency } from "@/lib/formatters";
import { CurrencyCodeType } from "../../../types";

interface TransactionFooterProps {
  pendingTransactionsCount: number;
  totalAmount: number;
  currency: CurrencyCodeType;
  onCancel: () => void;
  onSubmit: () => void;
  isSubmitting: boolean;
  isEditing: boolean;
}

const TransactionFooter: React.FC<TransactionFooterProps> = ({
  pendingTransactionsCount,
  totalAmount,
  currency,
  onCancel,
  onSubmit,
  isSubmitting,
  isEditing,
}) => {
  const isSubmitDisabled = pendingTransactionsCount === 0 || isSubmitting || isEditing;

  return (
    <div className="bg-white border-t px-6 py-4 mt-auto">
      <div className="flex justify-between items-center mb-3">
        <div className="text-sm font-medium">
          <span className="text-gray-500">Pending:</span> {pendingTransactionsCount} transactions
        </div>
        {pendingTransactionsCount > 0 && (
          <div className="text-sm font-medium">
            <span className="text-gray-500">Total:</span>{" "}
            <span className={`${totalAmount >= 0 ? "text-green-600" : "text-red-600"}`}>
              {formatCurrency(Math.abs(totalAmount), currency)}
            </span>
          </div>
        )}
      </div>
      <div className="grid grid-cols-2 gap-2">
        <Button type="button" variant="outline" onClick={onCancel} className="h-10">
          Cancel
        </Button>

          <Button 
            type="button" 
            onClick={onSubmit}
            disabled={isSubmitDisabled} 
            className="h-10 bg-green-600 hover:bg-green-700"
          >
            {isSubmitting && (
              <Loader2Icon className="mr-2 h-4 w-4 animate-spin" />
            )}
            Submit All ({pendingTransactionsCount})
          </Button>
      </div>
    </div>
  );
};

export default TransactionFooter; 