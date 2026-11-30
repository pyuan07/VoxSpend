import { useState, useEffect, useMemo, useCallback } from "react";
import { useTranslation } from "react-i18next";
import { useTransactionStore } from "../../stores/transactionStore";
import { useCategoryStore } from "../../stores/categoryStore";
import { useTransactionModals } from "../../hooks/useTransactionModals";
import {
  Transaction,
  CurrencyCodeType,
  TransactionType,
} from "../../types";
import { CurrencyCode, getCurrencySymbol } from "../../types/currency";
import { PageWrapper } from "../../components/common";
import { DateRange } from "react-day-picker";
import { dateRangeToFilterParams } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";
import { parseDate } from "@/lib/dateUtils";
import { renderIcon } from "../../lib/iconRenderer";
import { TagList } from "@/components/ui/tag-badge";
import { formatCrossCurrencyDisplay } from "../../lib/currencyDisplay";
import { categoryDisplayName } from "@/lib/categoryName";

// Import Shadcn UI components
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import {
  Plus,
} from "lucide-react";

// Import components
import TransactionDetail from "../../components/transactions/TransactionDetail";
import CategorySelectModal from "../../components/categories/CategorySelectModal";
import { useQuickAddStore } from "../../stores/quickAddStore";
import { formatDate } from "@/lib/dateLocale";
import EditTransactionModal from "../../components/transactions/EditTransactionModal";
import { TransactionFilters } from "../../components/transactions/TransactionFilters";
import { PageHeader } from "@/components/ui/page-header";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";

// Interface for grouped transactions
interface DayGroup {
  date: Date;
  formattedDate: string;
  transactions: Transaction[];
  totalAmounts: { [currency: string]: number };
  currencies: CurrencyCodeType[];
}


// Extracted transaction list item for better reusability
interface TransactionListItemProps {
  transaction: Transaction;
  onClick: (_transaction: Transaction) => void;
}

const TransactionListItem = ({ 
  transaction, 
  onClick 
}: TransactionListItemProps) => {
  const { t } = useTranslation();
  
  
  return (
  <Card className="transition-colors hover:bg-muted/50">
    {/* A real button so the row works with the keyboard and screen readers, not only a mouse */}
    <button
      type="button"
      onClick={() => onClick(transaction)}
      className="block w-full rounded-[inherit] text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
    >
    <CardContent className="p-4">
      <div className="flex items-center gap-4">
        {/* Category icon with circular background */}
        <div 
          className="w-12 h-12 rounded-full flex items-center justify-center text-white"
          style={{ backgroundColor: transaction.categoryColor || '#e5e7eb' }}
        >
          {renderIcon(transaction.categoryIcon, transaction.type, "w-6 h-6 text-white")}
        </div>

        {/* Description and category */}
        <div className="flex-1 min-w-0">
          <div className="font-medium text-foreground truncate">{transaction.description}</div>
          <div className="flex items-center gap-2 flex-wrap">
            <div className="text-sm text-muted-foreground">{categoryDisplayName(t, transaction.categoryName)}</div>
            {transaction.tags && transaction.tags.length > 0 && (
              <TagList 
                tags={transaction.tags} 
                maxVisible={3} 
                size="sm" 
                showIcon={false}
              />
            )}
          </div>
          {transaction.notes && (
            <div className="text-xs text-muted-foreground truncate">{transaction.notes}</div>
          )}
        </div>

        {/* Amount */}
        <div className="font-medium text-right">
          {(() => {
            const display = formatCrossCurrencyDisplay(
              transaction.amount,
              transaction.currency,
              transaction.originalAmount,
              transaction.originalCurrency,
              transaction.exchangeRate,
              { compact: true, showAccountInfo: false }
            );
            
            const isExpense = transaction.type === TransactionType.Expense || transaction.type === TransactionType.TransferOut;
            const isTransfer = transaction.type === TransactionType.TransferOut || transaction.type === TransactionType.TransferIn;
            const amountColor = isTransfer ? "text-transfer" : isExpense ? "text-expense" : "text-income";
            const amountPrefix = isExpense ? "-" : "+";
            
            return (
              <div>
                <span className={amountColor}>
                  {amountPrefix}
                  <span className="whitespace-nowrap">
                    {display.primary}
                  </span>
                </span>
                {display.secondary && (
                  <div className="text-xs text-muted-foreground mt-0.5">
                    {display.secondary}
                  </div>
                )}
                <div className="text-xs text-muted-foreground">
                  {(transaction.type === TransactionType.TransferOut || transaction.type === TransactionType.TransferIn) && (
                    <span className="text-transfer">• {t('transfer')}</span>
                  )}
                </div>
              </div>
            );
          })()}
        </div>
      </div>
    </CardContent>
    </button>
  </Card>
  );
};

const TransactionListPage = () => {
  const { t } = useTranslation();
  
  // Get state and actions from Zustand store
  const {
    transactions,
    isLoading,
    error,
    filter,
    pagination,
    fetchTransactions,
    setFilter,
    addCategoryFilter,
    removeCategoryFilter,
    clearCategoryFilter,
  } = useTransactionStore();

  const { categories, fetchCategories, filterByType } =
    useCategoryStore();

  // Use the transaction modals hook for modal state management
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

  // Local UI state
  const [groupedTransactions, setGroupedTransactions] = useState<DayGroup[]>([]);
  const openQuickAdd = useQuickAddStore((state) => state.open);
  const [isCategoryModalOpen, setIsCategoryModalOpen] = useState(false);
  const [isFilterModalOpen, setIsFilterModalOpen] = useState(false);

  // Date state for the date picker - used with react-day-picker
  const [dateRange, setDateRange] = useState<DateRange | undefined>(
    filter.startDate || filter.endDate
      ? {
          from: filter.startDate ? new Date(filter.startDate) : undefined,
          to: filter.endDate ? new Date(filter.endDate) : undefined,
        }
      : undefined
  );

  // Load data on component mount
  useEffect(() => {
    fetchTransactions();
    fetchCategories();
  }, []);

  
  // Format date for day headers
  const formatDayHeader = useCallback((date: Date) => {
    const today = new Date();
    const yesterday = new Date(today);
    yesterday.setDate(yesterday.getDate() - 1);

    // Compare only the date parts, ignoring time
    const isSameDay = (date1: Date, date2: Date) => 
      date1.getFullYear() === date2.getFullYear() &&
      date1.getMonth() === date2.getMonth() &&
      date1.getDate() === date2.getDate();

    const isToday = isSameDay(date, today);
    const isYesterday = isSameDay(date, yesterday);

    if (isToday) {
      return t('today').toUpperCase();
    } else if (isYesterday) {
      return t('yesterday').toUpperCase();
    } else {
      // Format using user's locale
      const formattedDate = formatDate(date, {
        weekday: "short",
        month: "short",
        day: "numeric",
        year: "numeric",
      }).toUpperCase();
      
      return formattedDate;
    }
  }, [t]);

  // Memoized function to group transactions by day
  const groupTransactionsByDay = useCallback((transactions: Transaction[]): DayGroup[] => {
    if (!transactions.length) return [];
    
    const groups: Record<string, Transaction[]> = {};

    // Group transactions by date
    transactions.forEach((transaction) => {
      // Create a key based on the date part of the ISO string
      // This ensures we're grouping by the displayed date, not the internal Date
      const datePart = transaction.transactionDate.split('T')[0]; // Gets YYYY-MM-DD
      
      if (!groups[datePart]) {
        groups[datePart] = [];
      }

      groups[datePart].push(transaction);
    });

    // Convert groups to array
    const groupArray: DayGroup[] = Object.entries(groups).map(
      ([dateStr, transactions]) => {
        // Parse date directly from the YYYY-MM-DD string for display
        const date = parseDate(dateStr);
        
        // Calculate net amounts by currency, excluding transfers
        const totalAmounts: { [currency: string]: number } = {};
        
        transactions.forEach((t) => {
          // Skip transfer transactions as they don't represent income/expense
          if (t.type === TransactionType.TransferOut || t.type === TransactionType.TransferIn) {
            return;
          }
          
          const currency = t.currency as CurrencyCodeType;
          if (!totalAmounts[currency]) {
            totalAmounts[currency] = 0;
          }
          
          // Calculate adjusted amount based on transaction type
          const adjustedAmount = t.type === TransactionType.Expense 
            ? -Math.abs(t.amount)
            : Math.abs(t.amount);
          
          totalAmounts[currency] += adjustedAmount;
        });

        // Get all currencies that have transactions (excluding zero amounts)
        const currencies = Object.keys(totalAmounts).filter(currency => 
          totalAmounts[currency] !== 0
        ) as CurrencyCodeType[];

        return {
          date,
          formattedDate: formatDayHeader(date),
          transactions,
          totalAmounts,
          currencies,
        };
      }
    );

    // Don't re-sort the groups - preserve API's sort order for the dates
    // This allows the selected sort options to take effect
    return groupArray;
  }, [formatDayHeader]);

  // Group transactions when they change
  useEffect(() => {
    const grouped = groupTransactionsByDay(transactions);
    setGroupedTransactions(grouped);
  }, [transactions, groupTransactionsByDay]);

  // Update filtered categories when transaction type changes
  useEffect(() => {
    filterByType(filter.type);
  }, [filter.type, categories, filterByType]);

  // Handle date range changes
  const handleDateRangeChange = useCallback(
    (range: DateRange | undefined) => {
      setDateRange(range);
      // Convert the date range to filter parameters
      const { startDate, endDate } = dateRangeToFilterParams(range);
      setFilter({ startDate, endDate });
    },
    [setFilter]
  );

  // Handle filter changes
  const handleFilterChange = useCallback((
    name: string,
    value: string | number | boolean | undefined
  ) => {
    setFilter({ [name]: value });
  }, [setFilter]);



  // Memoize total pages calculation
  const totalPages = useMemo(() => {
    return pagination.totalPages;
  }, [pagination.totalPages]);

  // Change page
  const handlePageChange = useCallback((newPage: number) => {
    if (newPage > 0 && newPage <= totalPages) {
      handleFilterChange("pageNumber", newPage);
    }
  }, [totalPages, handleFilterChange]);






  // Set default filter values if not present
  useEffect(() => {
    if (!filter.sortBy) {
      setFilter({ sortBy: "TransactionDate" });
    }
  }, [filter.sortBy, setFilter]);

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

  // Handle category selection from modal
  const handleCategoriesSelected = useCallback((categoryIds: number[]) => {
    // First clear existing categories if any
    clearCategoryFilter();
    
    // Then add each selected category
    categoryIds.forEach(id => {
      addCategoryFilter(id);
    });
  }, [clearCategoryFilter, addCategoryFilter]);

  return (
    <PageWrapper>
      <div>
        <PageHeader
          title={t('transactions')}
          actions={
            <>
            <TransactionFilters 
              filter={filter}
              onFilterChange={handleFilterChange}
              onDateRangeChange={handleDateRangeChange}
              dateRange={dateRange}
              onOpenCategoryModal={() => setIsCategoryModalOpen(true)}
              removeCategoryFilter={removeCategoryFilter}
              clearCategoryFilter={clearCategoryFilter}
              asButton={true}
              isOpen={isFilterModalOpen}
              onOpenChange={setIsFilterModalOpen}
              onClearFilters={clearFilters}
            />
            <Button onClick={openQuickAdd} className="gap-2">
              <Plus className="h-4 w-4" />
              {t('addTransaction')}
            </Button>
            </>
          }
        />

        
        {/* Category Select Modal */}
        <CategorySelectModal
          isOpen={isCategoryModalOpen}
          onClose={() => setIsCategoryModalOpen(false)}
          selectedCategoryIds={filter.categoryIds || []}
          onCategoriesSelected={handleCategoriesSelected}
          multiple={true}
        />

        {/* Transaction List */}
        {/* Spinner only on the first load; later reloads (paging, filters) keep the list visible */}
        {isLoading && transactions.length === 0 ? (
          <LoadingState message={t('loadingTransactions')} />
        ) : error ? (
          <ErrorState message={error} onRetry={fetchTransactions} />
        ) : transactions.length === 0 ? (
          <Card>
            <CardContent className="py-10 text-center">
              <svg
                className="w-16 h-16 text-muted-foreground mx-auto mb-4"
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth={1}
                  d="M19 11H5m14 0a2 2 0 012 2v6a2 2 0 01-2 2H5a2 2 0 01-2-2v-6a2 2 0 012-2m14 0V9a2 2 0 00-2-2M5 11V9a2 2 0 012-2m0 0V5a2 2 0 012-2h6a2 2 0 012 2v2M7 7h10"
                />
              </svg>
              <h3 className="text-lg font-medium text-foreground mb-1">
                {hasActiveFilters ? t('noTransactionsFound') : t('noTransactionsYet')}
              </h3>
              <p className="text-muted-foreground mb-3">
                {hasActiveFilters
                  ? t('adjustFiltersToFindTransactions', 'Adjust your filters to find transactions')
                  : t('noTransactionsYetHint')}
              </p>
              {hasActiveFilters ? (
                <Button variant="outline" onClick={clearFilters}>
                  {t('ux.clearFilters')}
                </Button>
              ) : (
                <Button onClick={openQuickAdd}>
                  {t('addTransaction')}
                </Button>
              )}
            </CardContent>
          </Card>
        ) : (
          <div
            className={isLoading ? "pointer-events-none opacity-60 transition-opacity" : "transition-opacity"}
            aria-busy={isLoading}
          >
            <div className="space-y-6">
              {/* Sort the groups by date for display if sorting by date,
                  otherwise use the order returned by the API */}
              {(filter.sortBy === "TransactionDate" ? 
                // If sorting by date, sort groups by date
                [...groupedTransactions].sort((a, b) => 
                  filter.sortDescending ? 
                    b.date.getTime() - a.date.getTime() : // descending
                    a.date.getTime() - b.date.getTime()   // ascending
                ) : 
                // Otherwise use the original order from API
                groupedTransactions
              ).map((group) => (
                <div key={group.formattedDate} className="space-y-1">
                  {/* Day header with total */}
                  <div className="bg-muted/50 p-3 rounded-lg flex justify-between items-center">
                    <div className="font-medium text-foreground">
                      {group.formattedDate}
                    </div>
                    <div className="text-right">
                      {group.currencies.length === 0 ? (
                        <div className="font-medium text-muted-foreground text-sm">
                          {t('transfersOnly', 'Transfers only')}
                        </div>
                      ) : (
                        <div className="flex gap-3 justify-end items-center">
                          {group.currencies.map((currency) => {
                            const amount = group.totalAmounts[currency];
                            return (
                              <div
                                key={currency}
                                className={`font-bold ${
                                  amount < 0
                                    ? "text-destructive"
                                    : "text-success"
                                }`}
                              >
                                {amount < 0 ? "-" : ""}
                                <span className="whitespace-nowrap">
                                  {getCurrencySymbol(currency as CurrencyCode)}
                                  {formatCurrency(Math.abs(amount), currency as CurrencyCodeType, false)}
                                </span>
                              </div>
                            );
                          })}
                        </div>
                      )}
                    </div>
                  </div>

                  {/* Transactions for the day */}
                  {group.transactions.map((transaction) => (
                    <TransactionListItem 
                      key={transaction.id}
                      transaction={transaction}
                      onClick={handleTransactionClick}
                    />
                  ))}
                </div>
              ))}
            </div>

            {/* Pagination */}
            <div className="mt-6 flex flex-col-reverse items-center gap-3 sm:flex-row sm:justify-between">
              <div className="text-sm text-muted-foreground">
                {t('showing')}{" "}
                <span className="font-medium">{transactions.length}</span> {t('of')}{" "}
                <span className="font-medium">{pagination.totalCount}</span>{" "}
                {t('results')}
              </div>
              <div className="flex items-center gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => handlePageChange(pagination.pageNumber - 1)}
                  disabled={pagination.pageNumber === 1}
                >
                  {t('previous')}
                </Button>
                <div className="flex items-center whitespace-nowrap px-3 py-1 text-sm tabular-nums text-foreground">
                  {pagination.pageNumber} / {totalPages}
                </div>
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => handlePageChange(pagination.pageNumber + 1)}
                  disabled={pagination.pageNumber === totalPages}
                >
                  {t('next')}
                </Button>
              </div>
            </div>
          </div>
        )}


        {/* Edit Transaction Modal */}
        <EditTransactionModal
          isOpen={isEditModalOpen}
          onClose={handleCloseModals}
          transaction={selectedTransaction || undefined}
          onSubmit={handleUpdateTransaction}
          isSubmitting={isSubmitting}
        />

        {/* Transaction Detail Component */}
        <TransactionDetail
          transaction={selectedTransaction || undefined}
          isOpen={isViewModalOpen}
          onClose={handleCloseModals}
          onEdit={handleEditTransaction}
          onDelete={handleDeleteTransaction}
        />

      </div>
    </PageWrapper>
  );
};

export default TransactionListPage;