import { useCallback, useState } from "react";
import { Transaction, UpdateTransactionRequest, CurrencyCodeType } from "../../types";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { ArrowLeftIcon, XIcon } from "lucide-react";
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

interface EditTransactionBodyProps {
  transaction?: Transaction;
  onSubmit: (transactionId: number, data: UpdateTransactionRequest) => Promise<void>;
  /** After a successful save. */
  onDone: () => void;
  /** Cancel: back to the detail view when the editor was opened from it, else close. */
  onCancel: () => void;
  /** Shows a back arrow in the header (the editor replaced the detail view in the same sheet). */
  showBack?: boolean;
  isSubmitting: boolean;
  submitError?: string;
}

/** The edit form with its header, for use inside a dialog (EditTransactionModal or the detail sheet). */
export const EditTransactionBody = ({
  transaction,
  onSubmit,
  onDone,
  onCancel,
  showBack = false,
  isSubmitting,
  submitError,
}: EditTransactionBodyProps) => {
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
          title: t('transactionUpdatedSuccessfully'),
          description: transaction.description,
        });
        onDone();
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
    [transaction, onSubmit, onDone, toast, t]
  );

  return (
    <>
      <div className="sticky top-0 z-10 border-b border-border bg-card px-4 pb-3 pt-6 sm:px-6 sm:pt-4">
        <DialogHeader className="flex-row items-center gap-2 space-y-0 text-left">
          {showBack && (
            <button
              type="button"
              onClick={onCancel}
              aria-label={t('ux.backToDetails')}
              className="-ml-2 rounded-md p-1.5 text-muted-foreground hover:bg-muted hover:text-foreground"
            >
              <ArrowLeftIcon className="h-5 w-5" aria-hidden />
            </button>
          )}
          <DialogTitle className="text-foreground">{t('editTransaction')}</DialogTitle>
        </DialogHeader>
      </div>

      <div className="min-h-0 flex-1 overflow-y-auto bg-card p-6 pt-4">
        {submitError && (
          <div className="mb-4 flex items-center rounded border border-destructive/30 bg-destructive/10 px-4 py-3 text-destructive">
            <XIcon className="mr-2 h-4 w-4" />
            {submitError}
          </div>
        )}

        {transaction && (
          <TransactionForm
            transaction={transaction}
            onSubmitTransaction={handleSubmit}
            onCancel={onCancel}
            isEditing={true}
            defaultCurrency={transaction.currency as CurrencyCodeType}
            isSubmitting={localSubmitting || isSubmitting}
            hideTitle={true}
          />
        )}
      </div>
    </>
  );
};

const EditTransactionModal = ({
  isOpen,
  onClose,
  transaction,
  onSubmit,
  isSubmitting,
  submitError,
}: EditTransactionModalProps) => (
  <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
    <DialogContent className="flex flex-col overflow-hidden border border-border bg-card p-0 sm:p-0 sm:max-w-[550px]">
      <EditTransactionBody
        transaction={transaction}
        onSubmit={onSubmit}
        onDone={onClose}
        onCancel={onClose}
        isSubmitting={isSubmitting}
        submitError={submitError}
      />
    </DialogContent>
  </Dialog>
);

export default EditTransactionModal;
