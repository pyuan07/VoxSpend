import { useCallback } from "react";
import { useNavigate } from "react-router-dom";
import { useTransactionStore } from "@/stores/transactionStore";
import type { TransactionFilter } from "@/types";

/** Opens the transaction list showing only what the filter matches (every other filter is cleared). */
export const useOpenTransactions = () => {
  const navigate = useNavigate();
  const showOnly = useTransactionStore((state) => state.showOnly);
  return useCallback(
    (filter: Partial<TransactionFilter>) => {
      showOnly(filter);
      void navigate("/transactions");
    },
    [navigate, showOnly]
  );
};
