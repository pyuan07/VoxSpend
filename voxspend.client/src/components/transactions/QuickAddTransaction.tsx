import { useState } from "react";
import { useTranslation } from "react-i18next";
import { CreateTransactionRequest } from "@/types";
import { useQuickAddStore } from "@/stores/quickAddStore";
import { useTransactionStore } from "@/stores/transactionStore";
import TransactionModal from "./TransactionModal";

/** The single add-transaction sheet, mounted once by MainLayout and opened through useQuickAddStore. */
const QuickAddTransaction = () => {
  const { t } = useTranslation();
  const { isOpen, close, markSaved, defaultDate } = useQuickAddStore();
  const { createTransaction, createTransactionBatch } = useTransactionStore();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | undefined>();

  const handleSubmit = async (data: CreateTransactionRequest | CreateTransactionRequest[]) => {
    setIsSubmitting(true);
    setSubmitError(undefined);
    try {
      if (Array.isArray(data)) {
        if (data.length > 0) await createTransactionBatch(data);
      } else {
        await createTransaction(data);
      }
      markSaved();
    } catch (err) {
      setSubmitError(t("failedToProcess"));
      throw err; // keeps the drafts open for another try
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleClose = () => {
    setSubmitError(undefined);
    close();
  };

  return (
    <TransactionModal
      isOpen={isOpen}
      onClose={handleClose}
      onSubmit={handleSubmit}
      isSubmitting={isSubmitting}
      submitError={submitError}
      title={t("addNewTransaction")}
      defaultDate={defaultDate}
    />
  );
};

export default QuickAddTransaction;
