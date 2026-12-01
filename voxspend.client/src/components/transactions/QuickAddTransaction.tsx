import { useState } from "react";
import { useTranslation } from "react-i18next";
import { CreateTransactionRequest } from "@/types";
import { useQuickAddStore } from "@/stores/quickAddStore";
import { useTransactionStore } from "@/stores/transactionStore";
import TransactionModal from "./TransactionModal";

const savedIds = (saved: unknown): number[] =>
  Array.isArray(saved)
    ? saved.map((tx) => (tx as { id?: unknown } | null)?.id).filter((id): id is number => typeof id === "number")
    : [];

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
      // Ids of what was saved, so lists can highlight it. The responses aren't always in the expected
      // shape, so anything unexpected just means no highlight.
      let saved: unknown = [];
      if (Array.isArray(data)) {
        if (data.length > 0) saved = await createTransactionBatch(data);
      } else {
        saved = [await createTransaction(data)];
      }
      markSaved(savedIds(saved));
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
