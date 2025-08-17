import { useState, useEffect, useMemo, useCallback } from "react";
import { useTranslation } from "react-i18next";
import { useTransactionStore } from "../../stores/transactionStore";
import { useCategoryStore } from "../../stores/categoryStore";
import {
  Transaction,
  CreateTransactionRequest,
  CurrencyCodeType,
  UpdateTransactionRequest,
  TransactionType,
} from "../../types";
import { CurrencyCode, getCurrencySymbol } from "../../types/currency";
import { PageWrapper } from "../../components/common";
import { DateRange } from "react-day-picker";
import { dateRangeToFilterParams } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";
import { parseDate } from "@/lib/dateUtils";
import { renderCategoryIcon } from "../../lib/categorySymbolMapping";
import { TagList } from "@/components/ui/tag-badge";
import { formatCrossCurrencyDisplay } from "../../lib/currencyDisplay";

// Import Shadcn UI components
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import {
  Plus,
} from "lucide-react";

// Import components
import TransactionDetail from "../../components/transactions/TransactionDetail";
import CategorySelectModal from "../../components/categories/CategorySelectModal";
import TransactionModal from "../../components/transactions/TransactionModal";
import EditTransactionModal from "../../components/transactions/EditTransactionModal";
import { TransactionFilters } from "../../components/transactions/TransactionFilters";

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
  
  // Helper function to translate category names
  const getCategoryDisplayName = (categoryName: string) => {
    if (!categoryName) return '';
    
    // Convert to lowercase, replace & with 'and', then remove spaces/special characters for translation key
    const key = categoryName.toLowerCase()
      .replace(/&/g, 'and')
      .replace(/[^a-z0-9]/g, '');
    
    // Try to get translation, with fallback to original name
    const translatedName = t(`categoryNames.${key}`, { defaultValue: categoryName });
    
    return translatedName;
  };
  
  return (
  <Card
    key={transaction.id}
    className="cursor-pointer hover:bg-muted/50 transition-colors"
    onClick={() => onClick(transaction)}
  >
    <CardContent className="p-4">
      <div className="flex items-center gap-4">
        {/* Category icon with circular background */}
        <div 
          className="w-12 h-12 rounded-full flex items-center justify-center text-white"
          style={{ backgroundColor: transaction.categoryColor || '#e5e7eb' }}
        >
          {renderCategoryIcon(transaction.categoryName, transaction.type, "w-6 h-6 text-white")}
        </div>

        {/* Description and category */}
        <div className="flex-1 min-w-0">
          <div className="font-medium text-foreground truncate">{transaction.description}</div>
          <div className="flex items-center gap-2 flex-wrap">
            <div className="text-sm text-muted-foreground">{getCategoryDisplayName(transaction.categoryName)}</div>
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
            const amountColor = isExpense ? "text-red-600 dark:text-red-400" : "text-green-600 dark:text-green-400";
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
                    <span className="text-blue-600 dark:text-blue-400">• {t('transfer')}</span>
                  )}
                </div>
              </div>
            );
          })()}
        </div>
      </div>
    </CardContent>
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
    createTransaction,
    createTransactionBatch,
    updateTransaction,
    deleteTransaction,
    setSelectedTransaction,
    addCategoryFilter,
    removeCategoryFilter,
    clearCategoryFilter,
  } = useTransactionStore();

  const { categories, fetchCategories, filterByType } =
    useCategoryStore();

  // Local UI state
  const [groupedTransactions, setGroupedTransactions] = useState<DayGroup[]>([]);
  const [isAddModalOpen, setIsAddModalOpen] = useState(false);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [isViewModalOpen, setIsViewModalOpen] = useState(false);
  const [isCategoryModalOpen, setIsCategoryModalOpen] = useState(false);
  const [isFilterModalOpen, setIsFilterModalOpen] = useState(false);
  const [selectedTransaction, setLocalSelectedTransaction] =
    useState<Transaction | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | undefined>();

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
      const formattedDate = date.toLocaleDateString(undefined, {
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

  // Open view modal with Transaction data
  const handleViewTransaction = useCallback((transaction: Transaction) => {
    setLocalSelectedTransaction(transaction);
    setSelectedTransaction(transaction);
    setIsViewModalOpen(true);
  }, [setSelectedTransaction]);

  // Handle create or update Transaction submission
  const handleSubmitTransaction = async (data: CreateTransactionRequest | CreateTransactionRequest[]) => {
    try {
      setIsSubmitting(true);
      setSubmitError(undefined);
      
      // Handle different types of submissions
      if (Array.isArray(data)) {
        // Batch creation
        if (data.length > 0) {
          await createTransactionBatch(data);
        }
      } else {
        // Single transaction creation
        await createTransaction(data as CreateTransactionRequest);
        setIsAddModalOpen(false);
      }
    } catch (err) {
      console.error("Failed to process transaction", err);
      setSubmitError(t('failedToProcess'));
    } finally {
      setIsSubmitting(false);
    }
  };

  // Close modals and reset states
  const handleCloseModals = useCallback(() => {
    setIsAddModalOpen(false);
    setIsEditModalOpen(false);
    setIsViewModalOpen(false);
    setLocalSelectedTransaction(null);
    setSelectedTransaction(null);
    setSubmitError(undefined);
  }, [setSelectedTransaction]);

  // Handle delete Transaction
  const handleDeleteTransaction = useCallback(async () => {
    if (!selectedTransaction) return;

    if (window.confirm(t('deleteConfirm'))) {
      try {
        await deleteTransaction(selectedTransaction.id);
        handleCloseModals();
      } catch (err) {
        alert(t('failedToDelete'));
        console.error(err);
      }
    }
  }, [selectedTransaction, deleteTransaction, handleCloseModals, t]);

  // Open edit modal with Transaction data (only for non-transfer transactions)
  const handleEditTransaction = useCallback(() => {
    if (!selectedTransaction) return;
    
    // Prevent editing transfer transactions
    if (selectedTransaction.type === TransactionType.TransferOut || selectedTransaction.type === TransactionType.TransferIn) {
      return;
    }
    
    setIsViewModalOpen(false);
    setIsEditModalOpen(true);
  }, [selectedTransaction]);

  // Wrapper function to fix type mismatch with EditTransactionModal props
  const handleUpdateTransaction = useCallback(async (id: number, data: UpdateTransactionRequest) => {
    await updateTransaction(id, data);
  }, [updateTransaction]);

  // Set default filter values if not present
  useEffect(() => {
    if (!filter.sortBy) {
      setFilter({ sortBy: "TransactionDate" });
    }
  }, [filter.sortBy, setFilter]);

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
      <div className="container mx-auto px-4 py-8">
        <div className="flex justify-between items-center mb-6">
          <h1 className="text-2xl font-bold text-foreground">{t('transactions')}</h1>
          <div className="flex gap-2">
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
            />
            <Button onClick={() => setIsAddModalOpen(true)} className="gap-2">
              <Plus className="h-4 w-4" />
              {t('addTransaction')}
            </Button>
          </div>
        </div>

        
        {/* Category Select Modal */}
        <CategorySelectModal
          isOpen={isCategoryModalOpen}
          onClose={() => setIsCategoryModalOpen(false)}
          selectedCategoryIds={filter.categoryIds || []}
          onCategoriesSelected={handleCategoriesSelected}
          multiple={true}
        />

        {/* Transaction List */}
        {isLoading ? (
          <div className="text-center py-6">
            <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-primary mx-auto"></div>
            <p className="mt-2 text-muted-foreground">{t('loadingTransactions')}</p>
          </div>
        ) : error ? (
          <Card className="bg-destructive/10 border border-destructive/20">
            <CardContent className="py-4">
              <p className="text-destructive">{error}</p>
              <Button
                variant="outline"
                onClick={fetchTransactions}
                className="mt-2"
                size="sm"
              >
                {t('tryAgain')}
              </Button>
            </CardContent>
          </Card>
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
                {t('noTransactionsFound')}
              </h3>
              <p className="text-muted-foreground mb-3">
                {t('adjustFiltersToFindTransactions', 'Adjust your filters to find transactions')}
              </p>
              <Button onClick={() => setIsAddModalOpen(true)}>
                {t('addTransaction')}
              </Button>
            </CardContent>
          </Card>
        ) : (
          <>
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
                                    ? "text-red-600 dark:text-red-400"
                                    : "text-green-600 dark:text-green-400"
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
                      onClick={handleViewTransaction}
                    />
                  ))}
                </div>
              ))}
            </div>

            {/* Pagination */}
            <div className="flex justify-between items-center mt-6">
              <div className="text-sm text-muted-foreground">
                {t('showing')}{" "}
                <span className="font-medium">{transactions.length}</span> {t('of')}{" "}
                <span className="font-medium">{pagination.totalCount}</span>{" "}
                {t('results')}
              </div>
              <div className="flex space-x-2">
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => handlePageChange(pagination.pageNumber - 1)}
                  disabled={pagination.pageNumber === 1}
                >
                  {t('previous')}
                </Button>
                <div className="flex items-center px-3 py-1 text-sm bg-card border border-border rounded-md text-foreground">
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
          </>
        )}

        {/* Add Transaction Modal */}
        <TransactionModal
          isOpen={isAddModalOpen}
          onClose={handleCloseModals}
          onSubmit={handleSubmitTransaction}
          isSubmitting={isSubmitting}
          submitError={submitError}
          title={t('addNewTransaction')}
        />

        {/* Edit Transaction Modal */}
        <EditTransactionModal
          isOpen={isEditModalOpen}
          onClose={handleCloseModals}
          transaction={selectedTransaction || undefined}
          onSubmit={handleUpdateTransaction}
          isSubmitting={isSubmitting}
          submitError={submitError}
        />

        {/* Transaction Detail Component */}
        <TransactionDetail
          transaction={selectedTransaction || undefined}
          isOpen={isViewModalOpen}
          onClose={handleCloseModals}
          onEdit={handleEditTransaction}
          onDelete={handleDeleteTransaction}
        />

        {/* Floating action button for mobile */}
        <div className="fixed bottom-6 right-6 md:hidden">
          <Button
            onClick={() => setIsAddModalOpen(true)}
            size="lg"
            className="h-14 w-14 rounded-full shadow-lg"
          >
            <Plus className="h-6 w-6" />
          </Button>
        </div>
      </div>
    </PageWrapper>
  );
};

export default TransactionListPage;