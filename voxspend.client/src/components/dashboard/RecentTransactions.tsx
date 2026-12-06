import { useCallback, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { ChevronRight } from "lucide-react";
import TransactionService from "@/services/api/transactionService";
import { Transaction } from "@/types";
import { useTransactionModals } from "@/hooks/useTransactionModals";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { useJustSaved } from "@/hooks/useJustSaved";
import { TransactionRow } from "@/components/transactions/TransactionRow";
import TransactionDetail from "@/components/transactions/TransactionDetail";

const RECENT_COUNT = 6;

interface RecentTransactionsProps {
  /** Bumped after a save elsewhere (useQuickAddStore.savedAt), so the list reloads. */
  refreshKey?: number;
  /** Called after an edit or delete here, so the rest of the dashboard can refresh its totals. */
  onChanged?: () => void;
}

/**
 * The latest few transactions on the dashboard, so a newly recorded one is visible straight away.
 * Loads independently of the Transactions page's filters.
 */
export const RecentTransactions = ({ refreshKey, onChanged }: RecentTransactionsProps) => {
  const { t } = useTranslation();
  const [items, setItems] = useState<Transaction[] | null>(null);
  const [failed, setFailed] = useState(false);
  const justSaved = useJustSaved();

  const load = useCallback(async () => {
    try {
      const response = await TransactionService.getTransactions({
        pageNumber: 1,
        pageSize: RECENT_COUNT,
        sortBy: "TransactionDate",
        sortDescending: true,
      });
      setItems(response.items);
      setFailed(false);
    } catch {
      setFailed(true);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load, refreshKey]);

  const {
    selectedTransaction,
    isViewModalOpen,
    isEditModalOpen,
    isSubmitting,
    handleCloseModals,
    handleTransactionClick,
    handleEditTransaction,
    handleDeleteTransaction,
    handleUpdateTransaction,
    handleCancelEdit,
    editFromDetails,
  } = useTransactionModals({
    onTransactionChange: async () => {
      await load();
      onChanged?.();
    },
    onRemoved: (id) => setItems((current) => current?.filter((tx) => tx.id !== id) ?? null),
  });

  const renderContent = () => {
    if (failed) {
      return (
        <div className="flex items-center justify-between gap-3 px-4 py-3 text-sm">
          <span className="text-muted-foreground">{t("ux.recentFailed")}</span>
          <Button size="sm" variant="outline" onClick={() => void load()}>
            {t("ui.common.tryAgain")}
          </Button>
        </div>
      );
    }
    if (items === null) {
      // Placeholder rows, so the card doesn't jump when the list arrives
      return (
        <ul aria-hidden className="divide-y divide-border">
          {[0, 1, 2].map((row) => (
            <li key={row} className="flex items-center gap-3 px-4 py-3">
              <span className="h-9 w-9 animate-pulse rounded-full bg-muted" />
              <span className="flex-1 space-y-1.5">
                <span className="block h-3.5 w-2/5 animate-pulse rounded bg-muted" />
                <span className="block h-3 w-1/4 animate-pulse rounded bg-muted" />
              </span>
              <span className="h-3.5 w-16 animate-pulse rounded bg-muted" />
            </li>
          ))}
        </ul>
      );
    }
    if (items.length === 0) {
      return <p className="px-4 py-6 text-center text-sm text-muted-foreground">{t("ux.recentEmpty")}</p>;
    }
    return (
      <ul className="divide-y divide-border">
        {items.map((tx) => (
          <TransactionRow key={tx.id} transaction={tx} onClick={handleTransactionClick} showDate highlight={justSaved.has(tx.id)} />
        ))}
      </ul>
    );
  };

  return (
    <Card className="mb-6">
      <CardHeader className="flex flex-row items-center justify-between space-y-0 p-4 pb-2 sm:p-6 sm:pb-2">
        <CardTitle className="text-base">{t("ux.recentTitle")}</CardTitle>
        <Button asChild variant="ghost" size="sm" className="-mr-2 gap-1 text-primary hover:text-primary">
          <Link to="/transactions">
            {t("ux.viewAll")}
            <ChevronRight className="h-4 w-4" aria-hidden />
          </Link>
        </Button>
      </CardHeader>
      <CardContent className="p-0 pb-2">{renderContent()}</CardContent>

      <TransactionDetail
        transaction={selectedTransaction || undefined}
        isOpen={isViewModalOpen}
        onClose={handleCloseModals}
        onEdit={handleEditTransaction}
        onDelete={handleDeleteTransaction}
        editing={isEditModalOpen}
        editFromDetails={editFromDetails}
        onSubmitEdit={handleUpdateTransaction}
        onCancelEdit={handleCancelEdit}
        isSubmitting={isSubmitting}
      />
    </Card>
  );
};
