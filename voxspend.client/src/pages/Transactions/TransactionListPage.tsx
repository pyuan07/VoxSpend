import { useState, useEffect, useMemo, useCallback, useRef } from "react";
import { EmptyState } from "@/components/ui/empty-state";
import { useTranslation } from "react-i18next";
import { DateRange } from "react-day-picker";
import { Loader2, Mic, Receipt, X } from "lucide-react";
import { useTransactionStore } from "../../stores/transactionStore";
import { useCategoryStore } from "../../stores/categoryStore";
import { useAccountStore } from "../../stores/accountStore";
import { useTagStore } from "../../stores/tagStore";
import { useQuickAddStore } from "../../stores/quickAddStore";
import { useJustSaved } from "../../hooks/useJustSaved";
import { useTransactionModals } from "../../hooks/useTransactionModals";
import { Transaction, CurrencyCodeType, TransactionType } from "../../types";
import { PageWrapper } from "../../components/common";
import { dateRangeToFilterParams, getLocalDateString, parseDate } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";
import { formatDate } from "@/lib/dateLocale";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { PageHeader } from "@/components/ui/page-header";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";
import TransactionDetail from "../../components/transactions/TransactionDetail";
import CategorySelectModal from "../../components/categories/CategorySelectModal";
import { TransactionFilters } from "../../components/transactions/TransactionFilters";
import { TransactionSearch } from "../../components/transactions/TransactionSearch";
import { TransactionRow } from "../../components/transactions/TransactionRow";
import { TransactionSidePanel } from "../../components/transactions/TransactionSidePanel";
import { CurrencyReviewBanner } from "../../components/transactions/CurrencyReviewBanner";
import TransactionService, { TransactionTotals } from "../../services/api/transactionService";
import { filterChips, nonEmptyTotals } from "@/lib/transactionFilterChips";
import { categoryDisplayName } from "@/lib/categoryName";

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
    const key = getLocalDateString(parseDate(tx.transactionDate));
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
    removeCategoryFilter,
  } = useTransactionStore();
  const { categories, fetchCategories, filterByType } = useCategoryStore();
  const openQuickAdd = useQuickAddStore((state) => state.open);
  const savedAt = useQuickAddStore((state) => state.savedAt);
  const markSaved = useQuickAddStore((state) => state.markSaved);
  const justSaved = useJustSaved();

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
    deleteTransaction,
    editTransaction,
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

  const { accounts, fetchAccounts } = useAccountStore();
  useEffect(() => {
    if (accounts.length === 0) void fetchAccounts();
  }, [accounts.length, fetchAccounts]);

  // Only needed to name the tag the list is filtered to (a link from the Tags page)
  const { tags, getTags } = useTagStore();
  const tagMissing = filter.tagId !== undefined && tags.length === 0;
  useEffect(() => {
    if (tagMissing) void getTags();
  }, [tagMissing, getTags]);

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
    (name: string, value: string | number | boolean | undefined) => {
      if (name === "type" && value !== undefined && filter.categoryIds?.length) {
        // Categories of the other type would leave the list empty
        const categoryIds = filter.categoryIds.filter((id) => categories.find((c) => c.id === id)?.type === value);
        setFilter({ type: value as TransactionType, categoryIds });
        return;
      }
      setFilter({ [name]: value });
    },
    [setFilter, filter.categoryIds, categories]
  );

  const handleCategoriesSelected = useCallback(
    (categoryIds: number[]) => {
      setFilter({ categoryIds, categoryId: undefined });
    },
    [setFilter]
  );

  const hasActiveFilters = !!(
    filter.searchTerm ||
    filter.startDate ||
    filter.endDate ||
    filter.categoryIds?.length ||
    filter.type !== undefined ||
    filter.accountId !== undefined ||
    filter.tagId !== undefined ||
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
      accountId: undefined,
      tagId: undefined,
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

  // Totals for everything the filters match (not just the loaded page)
  const [totals, setTotals] = useState<TransactionTotals | null>(null);
  const categoryKey = (filter.categoryIds ?? []).join(",");
  useEffect(() => {
    let current = true;
    TransactionService.getTotals(filter)
      .then((result) => current && setTotals(result))
      .catch(() => current && setTotals(null));
    return () => {
      current = false;
    };
    // Only the filters the server applies
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter.startDate, filter.endDate, categoryKey, filter.type, filter.accountId, filter.tagId, filter.searchTerm, savedAt]);
  const totalLines = nonEmptyTotals(totals);

  // Load the next page when the end of the list scrolls into view (the button stays as a fallback)
  const sentinelRef = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const node = sentinelRef.current;
    if (!node || !hasMore || isLoadingMore || error || typeof IntersectionObserver === "undefined") return;
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) void loadMoreTransactions();
      },
      { rootMargin: "400px 0px" }
    );
    observer.observe(node);
    return () => observer.disconnect();
  }, [hasMore, isLoadingMore, error, loadMoreTransactions, transactions.length]);

  // Side panel: a category click shows only that category; clicking the only one shown shows all again
  const toggleCategory = (categoryId: number) => {
    const current = filter.categoryIds ?? [];
    const nextIds = current.length === 1 && current[0] === categoryId ? [] : [categoryId];
    setFilter({ categoryIds: nextIds, categoryId: undefined });
  };

  const chips = filterChips(filter);
  const chipLabel = (chip: (typeof chips)[number]) => {
    if (chip.kind === "category") {
      const category = categories.find((c) => c.id === chip.categoryId);
      return category ? categoryDisplayName(t, category.name) : `#${chip.categoryId}`;
    }
    if (chip.kind === "type") return t(chip.type === TransactionType.Income ? "income" : "expense");
    if (chip.kind === "account") return accounts.find((a) => a.id === chip.accountId)?.name ?? `#${chip.accountId}`;
    if (chip.kind === "tag") return `#${tags.find((tag) => tag.id === chip.tagId)?.name ?? chip.tagId}`;
    const fmt = (d?: string) => (d ? formatDate(parseDate(d), { month: "short", day: "numeric", year: "numeric" }) : "…");
    return `${fmt(chip.startDate)} – ${fmt(chip.endDate)}`;
  };
  const removeChip = (chip: (typeof chips)[number]) => {
    if (chip.kind === "date") handleDateRangeChange(undefined);
    else if (chip.kind === "category") removeCategoryFilter(chip.categoryId);
    else setFilter({ [chip.kind === "type" ? "type" : `${chip.kind}Id`]: undefined });
  };

  const renderBody = () => {
    if (isLoading && transactions.length === 0) return <LoadingState message={t("loadingTransactions")} />;
    if (error && transactions.length === 0) return <ErrorState message={error} onRetry={fetchTransactions} />;

    if (transactions.length === 0) {
      return (
        <EmptyState
          icon={Receipt}
          title={hasActiveFilters ? t("noTransactionsFound") : t("noTransactionsYet")}
          description={hasActiveFilters ? t("adjustFiltersToFindTransactions") : t("noTransactionsYetHint")}
          action={
            hasActiveFilters ? (
              <Button variant="outline" onClick={clearFilters}>
                {t("ux.clearFilters")}
              </Button>
            ) : (
              <Button onClick={openQuickAdd} className="gap-2">
                <Mic className="h-4 w-4" aria-hidden />
                {t("nav.record")}
              </Button>
            )
          }
        />
      );
    }

    return (
      <div className={cn("transition-opacity", isLoading && "pointer-events-none opacity-60")} aria-busy={isLoading}>
        <div className="space-y-4">
          {groups.map((group) => (
            <section key={group.key} aria-labelledby={`day-${group.key}`}>
              {/* Day header stays visible while scrolling through that day (below the phone's top bar, which hides on scroll) */}
              <div className="sticky top-[calc(var(--mobile-header-offset,3.5rem)+env(safe-area-inset-top))] z-[5] motion-safe:transition-[top] motion-safe:duration-200 -mx-1 flex items-baseline justify-between gap-3 bg-background px-1 py-1.5 lg:top-0">
                <h2 id={`day-${group.key}`} className="text-sm font-semibold text-foreground">
                  {dayLabel(group.date)}
                </h2>
                {/* With one transaction the day total would just repeat that row's amount */}
                {group.transactions.length > 1 && group.net.length > 0 && (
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
                  <TransactionRow
                    key={transaction.id}
                    transaction={transaction}
                    onClick={handleTransactionClick}
                    highlight={justSaved.has(transaction.id)}
                    onEdit={editTransaction}
                    onDelete={deleteTransaction}
                  />
                ))}
              </ul>
            </section>
          ))}
        </div>

        <div ref={sentinelRef} aria-hidden />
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
        description={t("ux.transactionsDescription")}
        // The filter bar takes its own row on laptops where it doesn't fit beside the title
        className="xl:flex-wrap"
        actions={
          <>
            <TransactionFilters
              filter={filter}
              accounts={accounts.filter((a) => a.isActive || a.id === filter.accountId)}
              onFilterChange={handleFilterChange}
              onDateRangeChange={handleDateRangeChange}
              dateRange={dateRange}
              onOpenCategoryModal={() => setIsCategoryModalOpen(true)}
              isOpen={isFilterModalOpen}
              onOpenChange={setIsFilterModalOpen}
              onClearFilters={clearFilters}
            />
            {/* No page-level Record button: the header (desktop) and the bottom bar (phones) already have one */}
          </>
        }
      />

      <CurrencyReviewBanner
        refreshKey={savedAt}
        onFixed={() => {
          void fetchTransactions();
          markSaved();
        }}
      />

      <div className="mb-5 space-y-3">
        <TransactionSearch value={filter.searchTerm || ""} onSearch={(term) => setFilter({ searchTerm: term })} />

        {/* What's filtered, each removable in one tap */}
        {chips.length > 0 && (
          <ul className="flex flex-wrap items-center gap-2" aria-label={t("ui.common.filters")}>
            {chips.map((chip) => (
              <li key={chip.key}>
                <button
                  type="button"
                  onClick={() => removeChip(chip)}
                  aria-label={t("ux.removeFilter", { name: chipLabel(chip) })}
                  className="inline-flex min-h-8 items-center gap-1 rounded-full border border-primary/30 bg-primary/10 py-1 pl-3 pr-2 text-xs font-medium text-primary hover:bg-primary/15"
                >
                  {chipLabel(chip)}
                  <X className="h-3.5 w-3.5" aria-hidden />
                </button>
              </li>
            ))}
            {chips.length > 1 && (
              <li>
                <button type="button" onClick={clearFilters} className="px-2 py-1 text-xs font-medium text-muted-foreground hover:text-foreground">
                  {t("ux.clearFilters")}
                </button>
              </li>
            )}
          </ul>
        )}

        {/* Totals for everything matched, so a filtered list answers "how much?" */}
        {totals && totals.count > 0 && (
          <p className="xl:hidden flex flex-wrap items-baseline gap-x-3 gap-y-1 text-sm text-muted-foreground" aria-live="polite">
            <span>{t("ux.transactionCount", { count: totals.count })}</span>
            {totalLines.map((line) => (
              <span key={line.currency} className="tabular-nums">
                {line.expense > 0 && (
                  <span className="font-semibold text-expense">−{formatCurrency(line.expense, line.currency as CurrencyCodeType)}</span>
                )}
                {line.expense > 0 && line.income > 0 && " · "}
                {line.income > 0 && (
                  <span className="font-semibold text-income">+{formatCurrency(line.income, line.currency as CurrencyCodeType)}</span>
                )}
              </span>
            ))}
          </p>
        )}
      </div>

      {/* Wide screens: the list plus a summary panel in the space to its right */}
      <div className="xl:grid xl:grid-cols-[minmax(0,1fr)_17rem] xl:items-start xl:gap-6">
        <div className="min-w-0">{renderBody()}</div>
        <aside className="sticky top-6 hidden xl:block" aria-label={t("ux.thisView")}>
          <TransactionSidePanel
            totals={totals}
            selectedCategoryIds={filter.categoryIds ?? []}
            onToggleCategory={toggleCategory}
          />
        </aside>
      </div>

      <CategorySelectModal
        isOpen={isCategoryModalOpen}
        onClose={() => setIsCategoryModalOpen(false)}
        selectedCategoryIds={filter.categoryIds || []}
        onCategoriesSelected={handleCategoriesSelected}
        multiple={true}
      />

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
    </PageWrapper>
  );
};

export default TransactionListPage;
