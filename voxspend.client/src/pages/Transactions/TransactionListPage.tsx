import { useState, useEffect, useMemo, useCallback } from "react";
import { useTranslation } from "react-i18next";
import { DateRange } from "react-day-picker";
import { Loader2, Mic, Receipt } from "lucide-react";
import { useTransactionStore } from "../../stores/transactionStore";
import { useCategoryStore } from "../../stores/categoryStore";
import { useQuickAddStore } from "../../stores/quickAddStore";
import { useTransactionModals } from "../../hooks/useTransactionModals";
import { Transaction, CurrencyCodeType, TransactionType } from "../../types";
import { PageWrapper } from "../../components/common";
import { dateRangeToFilterParams, parseDate } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";
import { formatDate } from "@/lib/dateLocale";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { PageHeader } from "@/components/ui/page-header";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";
import TransactionDetail from "../../components/transactions/TransactionDetail";
import EditTransactionModal from "../../components/transactions/EditTransactionModal";
import CategorySelectModal from "../../components/categories/CategorySelectModal";
import { TransactionFilters } from "../../components/transactions/TransactionFilters";
import { TransactionSearch } from "../../components/transactions/TransactionSearch";
import { TransactionRow } from "../../components/transactions/TransactionRow";

interface DayGroup {
  key: string;
  date: Date;
  transactions: Transaction[];
  /** Income minus expenses per currency (transfers left out). */
  net: [CurrencyCodeType, number][];
}

const isTransfer = (tx: Transaction) =>
  tx.type === TransactionType.TransferOut || tx.type === TransactionType.TransferIn;

/** Group by the calendar day as the user entered it ("2026-11-19T…" → "2026-11-19"), keeping the API's order. */
function groupByDay(transactions: Transaction[]): DayGroup[] {
  const groups = new Map<string, Transaction[]>();
  for (const tx of transactions) {
    const key = tx.transactionDate.split("T")[0];
    groups.set(key, [...(groups.get(key) ?? []), tx]);
  }
  return [...groups.entries()].map(([key, items]) => {
    const net = new Map<CurrencyCodeType, number>();
    for (const tx of items) {
      if (isTransfer(tx)) continue;
      const signed = tx.type === TransactionType.Expense ? -Math.abs(tx.amount) : Math.abs(tx.amount);
      const currency = tx.currency as CurrencyCodeType;
      net.set(currency, (net.get(currency) ?? 0) + signed);
    }
    return { key, date: parseDate(key), transactions: items, net: [...net.entries()].filter(([, v]) => v !== 0) };
  });
}

const TransactionListPage = () => {
  const { t } = useTranslation();
  const {
    transactions,
    isLoading,
    isLoadingMore,
    error,
    filter,
    pagination,
    fetchTransactions,
    loadMoreTransactions,
    setFilter,
    addCategoryFilter,
    clearCategoryFilter,
  } = useTransactionStore();
  const { categories, fetchCategories, filterByType } = useCategoryStore();
  const openQuickAdd = useQuickAddStore((state) => state.open);
  const savedAt = useQuickAddStore((state) => state.savedAt);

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
  } = useTransactionModals();

  const [isCategoryModalOpen, setIsCategoryModalOpen] = useState(false);
  const [isFilterModalOpen, setIsFilterModalOpen] = useState(false);
  const [dateRange, setDateRange] = useState<DateRange | undefined>(
    filter.startDate || filter.endDate
      ? {
          from: filter.startDate ? new Date(filter.startDate) : undefined,
          to: filter.endDate ? new Date(filter.endDate) : undefined,
        }
      : undefined
  );

  useEffect(() => {
    void fetchCategories();
  }, [fetchCategories]);

  // Load on arrival, and again after something is recorded from the bottom bar or header.
  useEffect(() => {
    void fetchTransactions();
  }, [fetchTransactions, savedAt]);

  useEffect(() => {
    filterByType(filter.type);
  }, [filter.type, categories, filterByType]);

  const handleDateRangeChange = useCallback(
    (range: DateRange | undefined) => {
      setDateRange(range);
      const { startDate, endDate } = dateRangeToFilterParams(range);
      setFilter({ startDate, endDate });
    },
    [setFilter]
  );

  const handleFilterChange = useCallback(
    (name: string, value: string | number | boolean | undefined) => setFilter({ [name]: value }),
    [setFilter]
  );

  const handleCategoriesSelected = useCallback(
    (categoryIds: number[]) => {
      clearCategoryFilter();
      categoryIds.forEach((id) => addCategoryFilter(id));
    },
    [clearCategoryFilter, addCategoryFilter]
  );

  const hasActiveFilters = !!(
    filter.searchTerm ||
    filter.startDate ||
    filter.endDate ||
    filter.categoryIds?.length ||
    filter.type !== undefined ||
    filter.currency ||
    filter.minAmount !== undefined ||
    filter.maxAmount !== undefined
  );

  const clearFilters = useCallback(() => {
    setDateRange(undefined);
    setFilter({
      searchTerm: "",
      startDate: "",
      endDate: "",
      categoryId: undefined,
      categoryIds: [],
      type: undefined,
      currency: undefined,
      minAmount: undefined,
      maxAmount: undefined,
    });
  }, [setFilter]);

  const groups = useMemo(() => groupByDay(transactions), [transactions]);

  const dayLabel = (date: Date) => {
    const today = new Date();
    const yesterday = new Date();
    yesterday.setDate(today.getDate() - 1);
    const same = (a: Date, b: Date) => a.toDateString() === b.toDateString();
    if (same(date, today)) return t("today");
    if (same(date, yesterday)) return t("yesterday");
    return formatDate(date, {
      weekday: "short",
      month: "short",
      day: "numeric",
      ...(date.getFullYear() !== today.getFullYear() ? { year: "numeric" } : {}),
    });
  };

  const hasMore = transactions.length < pagination.totalCount;

  const renderBody = () => {
    if (isLoading && transactions.length === 0) return <LoadingState message={t("loadingTransactions")} />;
    if (error && transactions.length === 0) return <ErrorState message={error} onRetry={fetchTransactions} />;

    if (transactions.length === 0) {
      return (
        <div className="flex flex-col items-center rounded-xl border border-dashed border-border px-6 py-12 text-center">
          <Receipt className="mb-3 h-10 w-10 text-muted-foreground" aria-hidden />
          <h2 className="text-lg font-medium text-foreground">
            {hasActiveFilters ? t("noTransactionsFound") : t("noTransactionsYet")}
          </h2>
          <p className="mt-1 max-w-sm text-sm text-muted-foreground">
            {hasActiveFilters ? t("adjustFiltersToFindTransactions") : t("noTransactionsYetHint")}
          </p>
          <div className="mt-5">
            {hasActiveFilters ? (
              <Button variant="outline" onClick={clearFilters}>
                {t("ux.clearFilters")}
              </Button>
            ) : (
              <Button onClick={openQuickAdd} className="gap-2">
                <Mic className="h-4 w-4" aria-hidden />
                {t("nav.record")}
              </Button>
            )}
          </div>
        </div>
      );
    }

    return (
      <div className={cn("transition-opacity", isLoading && "pointer-events-none opacity-60")} aria-busy={isLoading}>
        <div className="space-y-5">
          {groups.map((group) => (
            <section key={group.key} aria-labelledby={`day-${group.key}`}>
              {/* Day header stays visible while scrolling through that day (below the phone's top bar) */}
              <div className="sticky top-[calc(3.5rem+env(safe-area-inset-top))] z-[5] -mx-1 flex items-baseline justify-between gap-3 bg-background px-1 py-2 lg:top-0">
                <h2 id={`day-${group.key}`} className="text-sm font-semibold text-foreground">
                  {dayLabel(group.date)}
                </h2>
                {group.net.length > 0 && (
                  <p className="flex gap-3 text-sm tabular-nums" aria-label={t("ux.dayNet")}>
                    {group.net.map(([currency, amount]) => (
                      <span key={currency} className={amount < 0 ? "text-expense" : "text-income"}>
                        {amount < 0 ? "−" : "+"}
                        {formatCurrency(Math.abs(amount), currency)}
                      </span>
                    ))}
                  </p>
                )}
              </div>
              <ul className="divide-y divide-border overflow-hidden rounded-xl border border-border bg-card shadow-sm">
                {group.transactions.map((transaction) => (
                  <TransactionRow key={transaction.id} transaction={transaction} onClick={handleTransactionClick} />
                ))}
              </ul>
            </section>
          ))}
        </div>

        <div className="mt-6 flex flex-col items-center gap-3">
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {t("ux.showingCount", { shown: transactions.length, total: pagination.totalCount })}
          </p>
          {hasMore && (
            <Button variant="outline" onClick={() => void loadMoreTransactions()} disabled={isLoadingMore} className="min-w-40">
              {isLoadingMore && <Loader2 className="animate-spin" aria-hidden />}
              {t("ux.loadMore")}
            </Button>
          )}
          {error && transactions.length > 0 && <p role="alert" className="text-sm text-destructive">{error}</p>}
        </div>
      </div>
    );
  };

  return (
    <PageWrapper>
      <PageHeader
        title={t("transactions")}
        actions={
          <>
            <TransactionFilters
              filter={filter}
              onFilterChange={handleFilterChange}
              onDateRangeChange={handleDateRangeChange}
              dateRange={dateRange}
              onOpenCategoryModal={() => setIsCategoryModalOpen(true)}
              isOpen={isFilterModalOpen}
              onOpenChange={setIsFilterModalOpen}
              onClearFilters={clearFilters}
            />
            <Button onClick={openQuickAdd} className="gap-2" title={t("ux.recordShortcut")}>
              <Mic className="h-4 w-4" aria-hidden />
              {t("nav.record")}
            </Button>
          </>
        }
      />

      <div className="mb-5">
        <TransactionSearch value={filter.searchTerm || ""} onSearch={(term) => setFilter({ searchTerm: term })} />
      </div>

      {renderBody()}

      <CategorySelectModal
        isOpen={isCategoryModalOpen}
        onClose={() => setIsCategoryModalOpen(false)}
        selectedCategoryIds={filter.categoryIds || []}
        onCategoriesSelected={handleCategoriesSelected}
        multiple={true}
      />

      <EditTransactionModal
        isOpen={isEditModalOpen}
        onClose={handleCloseModals}
        transaction={selectedTransaction || undefined}
        onSubmit={handleUpdateTransaction}
        isSubmitting={isSubmitting}
      />

      <TransactionDetail
        transaction={selectedTransaction || undefined}
        isOpen={isViewModalOpen}
        onClose={handleCloseModals}
        onEdit={handleEditTransaction}
        onDelete={handleDeleteTransaction}
      />
    </PageWrapper>
  );
};

export default TransactionListPage;
