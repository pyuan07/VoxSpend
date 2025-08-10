import { useState, useEffect, useMemo, useCallback } from "react";
import { useTranslation } from "react-i18next";
import { useTransactionStore } from "../../stores/transactionStore";
import { useCategoryStore } from "../../stores/categoryStore";
import {
  Transaction,
  CreateTransactionRequest,
  TransactionFilter,
  CurrencyCodeType,
  CurrencyCode,
  UpdateTransactionRequest,
} from "../../types";
import MainLayout from "../../components/layout/MainLayout";
import { DateRange } from "react-day-picker";
import { dateRangeToFilterParams } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";
import { parseDate } from "@/lib/dateUtils";
import { renderCategoryIcon } from "../../lib/categorySymbolMapping";
import { TagList } from "../ui/tag-badge";

// Import Shadcn UI components
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { DateRangePicker } from "@/components/ui/date-range-picker";
import {
  Plus,
  CreditCard,
  Coffee,
  ShoppingBag,
  DollarSign,
  Filter,
} from "lucide-react";

// Import components
import TransactionDetail from "../../components/transactions/TransactionDetail";
import CategorySelectModal from "../../components/categories/CategorySelectModal";
import TransactionModal from "../../components/transactions/TransactionModal";
import EditTransactionModal from "../../components/transactions/EditTransactionModal";

// Interface for grouped transactions
interface DayGroup {
  date: Date;
  formattedDate: string;
  transactions: Transaction[];
  totalAmount: number;
  currency: CurrencyCodeType;
}

// Extracted filter component for better organization
interface TransactionFiltersProps {
  filter: TransactionFilter;
  onFilterChange: (_name: string, _value: string | number | boolean | undefined) => void;
  onDateRangeChange: (_range: DateRange | undefined) => void;
  dateRange: DateRange | undefined;
  onOpenCategoryModal: () => void;
  removeCategoryFilter?: (_categoryId: number) => void;
  clearCategoryFilter?: () => void;
}

const TransactionFilters = ({ 
  filter, 
  onFilterChange, 
  onDateRangeChange, 
  dateRange,
  onOpenCategoryModal,
}: TransactionFiltersProps) => {
  const { t } = useTranslation();
  const hasCategoryFilters = filter.categoryIds && filter.categoryIds.length > 0;
  
  return (
    <Card className="mb-6">
      <CardContent className="pt-6">
        <div className="flex flex-col md:flex-row gap-6 items-end">
          {/* Search */}
          <div className="w-full md:w-1/4">
            <label className="block text-sm font-medium text-foreground mb-1">
              {t('search')}
            </label>
            <Input
              placeholder={t('search') + ' ' + t('transactions') + '...'}
              value={filter.searchTerm || ""}
              onChange={(e) => onFilterChange("searchTerm", e.target.value)}
              className="w-full"
            />
          </div>

          {/* Category Button */}
          <div className="w-full md:w-1/5">
            <label className="block text-sm font-medium text-foreground mb-1">
              {t('category')}
            </label>
            <Button 
              variant="outline" 
              className="w-full justify-between"
              onClick={onOpenCategoryModal}
            >
              <span>
                {hasCategoryFilters 
                  ? `${filter.categoryIds?.length} ${t('selected')}` 
                  : t('selectCategories')}
              </span>
              <Filter className="h-4 w-4 ml-2" />
            </Button>
          </div>

          {/* Date Range */}
          <div className="w-full md:w-1/3">
            <label className="block text-sm font-medium text-foreground mb-1">
              {t('dateRange')}
            </label>
            <DateRangePicker
              dateRange={dateRange}
              onRangeChange={onDateRangeChange}
              className="w-full"
            />
          </div>

          {/* Sort Direction */}
          <div className="w-full md:w-1/6">
            <label className="block text-sm font-medium text-foreground mb-1">
              {t('orderByDate')}
            </label>
            <Button
              variant="outline"
              onClick={() =>
                onFilterChange("sortDescending", !filter.sortDescending)
              }
              className="w-full justify-center"
            >
              {filter.sortDescending ? `${t('descending')} ↓` : `${t('ascending')} ↑`}
            </Button>
          </div>
        </div>
      </CardContent>
    </Card>
  );
};

// Extracted transaction list item for better reusability
interface TransactionListItemProps {
  transaction: Transaction;
  onClick: (_transaction: Transaction) => void;
  getCategoryIcon: (_categoryName: string, _type?: number) => React.ReactNode;
}

const TransactionListItem = ({ 
  transaction, 
  onClick, 
  getCategoryIcon 
}: TransactionListItemProps) => (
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
        <div className="flex-1">
          <div className="font-medium text-foreground">{transaction.description}</div>
          <div className="text-sm text-muted-foreground">{transaction.categoryName}</div>
          {transaction.notes && (
            <div className="text-xs text-muted-foreground">{transaction.notes}</div>
          )}
          {transaction.tags && transaction.tags.length > 0 && (
            <div className="mt-2">
              <TagList 
                tags={transaction.tags} 
                maxVisible={3} 
                size="sm" 
                showIcon={false}
              />
            </div>
          )}
        </div>

        {/* Amount */}
        <div className="font-medium text-right">
          <span className={transaction.type === 0 ? "text-red-600 dark:text-red-400" : "text-green-600 dark:text-green-400"}>
            {transaction.type === 0 ? "-" : ""}
            <span className="whitespace-nowrap">
              {CurrencyCode[transaction.currency as CurrencyCodeType]?.symbol || '$'}
              {formatCurrency(Math.abs(transaction.amount), transaction.currency as CurrencyCodeType, false)}
            </span>
          </span>
          <div className="text-xs text-muted-foreground">{transaction.currency}</div>
        </div>
      </div>
    </CardContent>
  </Card>
);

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
      // Format using date-fns to ensure consistent formatting
      const formattedDate = date.toLocaleDateString("en-US", {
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
        
        // Calculate net amount - consider transaction type
        const totalAmount = transactions.reduce((sum, t) => {
          // If type is expense (0) or amount is negative, subtract
          const adjustedAmount =
            t.type === 0 || t.amount < 0
              ? -Math.abs(t.amount)
              : Math.abs(t.amount);
          return sum + adjustedAmount;
        }, 0);

        // Determine predominant currency in the group
        const currencyCounts = transactions.reduce((acc, t) => {
          const currency = t.currency as CurrencyCodeType;
          acc[currency] = (acc[currency] || 0) + 1;
          return acc;
        }, {} as Record<string, number>);

        // Find the most common currency
        let predominantCurrency = "USD" as CurrencyCodeType;
        let maxCount = 0;
        
        Object.entries(currencyCounts).forEach(([currency, count]) => {
          if (count > maxCount) {
            maxCount = count;
            predominantCurrency = currency as CurrencyCodeType;
          }
        });

        return {
          date,
          formattedDate: formatDayHeader(date),
          transactions,
          totalAmount,
          currency: predominantCurrency,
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


  // Get icon for category
  const getCategoryIcon = useCallback((categoryName: string, type?: number) => {
    const isExpense = type === 0;

    // Base background color on transaction type
    const bgColorClass = isExpense ? "bg-red-100" : "bg-green-100";
    const textColorClass = isExpense ? "text-red-500" : "text-green-500";

    // Select icon based on category name
    let Icon = ShoppingBag;

    if (
      categoryName.toLowerCase().includes("coffee") ||
      categoryName.toLowerCase().includes("dining")
    ) {
      Icon = Coffee;
    } else if (
      categoryName.toLowerCase().includes("card") ||
      categoryName.toLowerCase().includes("payment")
    ) {
      Icon = CreditCard;
    } else if (
      categoryName.toLowerCase().includes("salary") ||
      categoryName.toLowerCase().includes("income")
    ) {
      Icon = DollarSign;
    }

    return (
      <div className={`p-3 rounded-full ${bgColorClass} ${textColorClass}`}>
        <Icon className="h-6 w-6" />
      </div>
    );
  }, []);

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

  // Open edit modal with Transaction data
  const handleEditTransaction = useCallback(() => {
    setIsViewModalOpen(false);
    setIsEditModalOpen(true);
  }, []);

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
    <MainLayout>
      <div className="container mx-auto px-4 py-8">
        <div className="flex justify-between items-center mb-6">
          <h1 className="text-2xl font-bold text-foreground">{t('transactions')}</h1>
          <Button onClick={() => setIsAddModalOpen(true)} className="gap-2">
            <Plus className="h-4 w-4" />
            {t('addTransaction')}
          </Button>
        </div>

        {/* Filters */}
        <TransactionFilters 
          filter={filter}
          onFilterChange={handleFilterChange}
          onDateRangeChange={handleDateRangeChange}
          dateRange={dateRange}
          onOpenCategoryModal={() => setIsCategoryModalOpen(true)}
          removeCategoryFilter={removeCategoryFilter}
          clearCategoryFilter={clearCategoryFilter}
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
                {t('adjustFilters')} {t('transaction').toLowerCase()}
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
                    <div
                      className={`font-bold ${
                        group.totalAmount < 0
                          ? "text-red-600 dark:text-red-400"
                          : "text-green-600 dark:text-green-400"
                      }`}
                    >
                      {group.totalAmount < 0 ? "-" : ""}
                      <span className="whitespace-nowrap">
                        {CurrencyCode[group.currency]?.symbol}
                        {formatCurrency(Math.abs(group.totalAmount), group.currency, false)}
                      </span>
                    </div>
                  </div>

                  {/* Transactions for the day */}
                  {group.transactions.map((transaction) => (
                    <TransactionListItem 
                      key={transaction.id}
                      transaction={transaction}
                      onClick={handleViewTransaction}
                      getCategoryIcon={getCategoryIcon}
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
    </MainLayout>
  );
};

export default TransactionListPage;