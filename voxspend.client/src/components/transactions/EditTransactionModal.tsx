import { useCallback, useState } from "react";
import { Transaction, UpdateTransactionRequest, CurrencyCodeType } from "../../types";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { XIcon } from "lucide-react";
import { useToast } from "@/hooks/use-toast";
import { useTranslation } from "react-i18next";
import TransactionForm from "./TransactionModal/TransactionForm";

interface EditTransactionModalProps {
  isOpen: boolean;
  onClose: () => void;
  transaction?: Transaction;
  onSubmit: (transactionId: number, data: UpdateTransactionRequest) => Promise<void>;
  isSubmitting: boolean;
  submitError?: string;
}

const EditTransactionModal = ({
  isOpen,
  onClose,
  transaction,
  onSubmit,
  isSubmitting,
  submitError,
}: EditTransactionModalProps) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const [localSubmitting, setLocalSubmitting] = useState(false);

  const handleSubmit = useCallback(
    async (updatedTransaction: UpdateTransactionRequest) => {
      if (!transaction) return;
      
      setLocalSubmitting(true);
      try {
        await onSubmit(transaction.id, updatedTransaction);
        toast({
          variant: "success",
          title: t('success'),
          description: t('transactionUpdatedSuccessfully'),
        });
        onClose();
      } catch (error) {
        toast({
          variant: "destructive",
          title: t('error'),
          description: error instanceof Error ? error.message : t('failedToUpdateTransaction'),
        });
      } finally {
        setLocalSubmitting(false);
      }
    },
    [transaction, onSubmit, onClose, toast, t]
  );

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[550px] max-h-[90vh] overflow-hidden p-0 flex flex-col bg-card border border-border">
        <div className="sticky top-0 z-10 bg-card pt-4 px-6 pb-2 border-b border-border">
          <DialogHeader>
            <DialogTitle className="text-foreground">{t('editTransaction')}</DialogTitle>
          </DialogHeader>
        </div>

        <div className="p-6 pt-4 overflow-y-auto flex-1 bg-card">
          {/* Error notification */}
          {submitError && (
            <div className="bg-red-50 dark:bg-red-950/20 border border-red-200 dark:border-red-800 text-red-600 dark:text-red-200 px-4 py-3 rounded flex items-center mb-4">
              <XIcon className="h-4 w-4 mr-2" />
              {submitError}
            </div>
          )}

          {/* Transaction Form */}
          {transaction && (
            <TransactionForm
              transaction={transaction}
              onSubmitTransaction={handleSubmit}
              onCancel={onClose}
              isEditing={true}
              defaultCurrency={transaction.currency as CurrencyCodeType}
              isSubmitting={localSubmitting || isSubmitting}
              hideTitle={true}
            />
          )}
        </div>
      </DialogContent>
    </Dialog>
  );
};

export default EditTransactionModal;