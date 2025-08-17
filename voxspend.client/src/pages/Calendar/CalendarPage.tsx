import React, { useState, useEffect } from 'react';
import { format, startOfMonth, endOfMonth, eachDayOfInterval, getDay, addMonths, subMonths, isSameDay } from 'date-fns';
import { ChevronLeftIcon, ChevronRightIcon, CalendarDaysIcon } from '@heroicons/react/24/outline';
import { PlusIcon, MinusIcon } from '@heroicons/react/24/solid';
import { useTranslation } from 'react-i18next';
import MainLayout from '@/components/layout/MainLayout';
import { transactionService } from '@/services/api';
import { Transaction, TransactionType } from '@/types';
import TransactionDetail from '@/components/transactions/TransactionDetail';
import EditTransactionModal from '@/components/transactions/EditTransactionModal';
import { useCurrency } from '@/hooks/useCurrency';
import { useTransactionModals } from '@/hooks/useTransactionModals';
import { renderCategoryIcon } from '@/lib/categorySymbolMapping';
import { TagList } from '@/components/ui/tag-badge';

interface DayData {
  date: Date;
  transactions: Transaction[];
  totalExpense: number;
  totalIncome: number;
  netAmount: number;
}

const CalendarPage: React.FC = () => {
  const [currentDate, setCurrentDate] = useState(new Date());
  const [selectedDate, setSelectedDate] = useState<Date | null>(null);
  const [dayData, setDayData] = useState<DayData[]>([]);
  const [loading, setLoading] = useState(true);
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
  
  const { formatCurrency } = useCurrency();

  const monthStart = startOfMonth(currentDate);
  const monthEnd = endOfMonth(currentDate);
  const calendarDays = eachDayOfInterval({ start: monthStart, end: monthEnd });

  // Add padding days for proper calendar grid
  const firstDayOfWeek = getDay(monthStart);
  const paddingDaysStart = Array(firstDayOfWeek).fill(null);
  const totalDaysNeeded = 42; // 6 weeks * 7 days
  const paddingDaysEnd = Array(totalDaysNeeded - calendarDays.length - paddingDaysStart.length).fill(null);

  const loadMonthData = async () => {
    try {
      setLoading(true);
      
      const response = await transactionService.getTransactions({
        startDate: format(monthStart, 'yyyy-MM-dd'),
        endDate: format(monthEnd, 'yyyy-MM-dd'),
        pageSize: 1000 // Get all transactions for the month
      });

      const transactions = response.items;
        
      // Group transactions by date
      const dataByDate: DayData[] = calendarDays.map(date => {
        const dateStr = format(date, 'yyyy-MM-dd');
        const dayTransactions = transactions.filter((t: Transaction) => 
          format(new Date(t.transactionDate), 'yyyy-MM-dd') === dateStr
        );

        const totalExpense = dayTransactions
          .filter((t: Transaction) => t.type === TransactionType.Expense)
          .reduce((sum: number, t: Transaction) => sum + t.amount, 0);
        
        const totalIncome = dayTransactions
          .filter((t: Transaction) => t.type === TransactionType.Income)
          .reduce((sum: number, t: Transaction) => sum + t.amount, 0);

        return {
          date,
          transactions: dayTransactions,
          totalExpense,
          totalIncome,
          netAmount: totalIncome - totalExpense
        };
      });

      setDayData(dataByDate);
    } catch (error) {
      console.error('Failed to load month data:', error);
    } finally {
      setLoading(false);
    }
  };

  // Use transaction modals hook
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
  } = useTransactionModals({
    onTransactionChange: loadMonthData
  });

  useEffect(() => {
    loadMonthData();
  }, [currentDate]);

  const navigateMonth = (direction: 'prev' | 'next') => {
    setCurrentDate(current => 
      direction === 'prev' ? subMonths(current, 1) : addMonths(current, 1)
    );
    setSelectedDate(null); // Clear selection when changing months
  };

  const getDayData = (date: Date): DayData | null => {
    return dayData.find(d => isSameDay(d.date, date)) || null;
  };

  const selectedDateData = selectedDate ? getDayData(selectedDate) : null;

  return (
    <MainLayout>
      <div className="p-6 md:p-6 sm:p-4">
        <div className="mb-6 md:mb-6 sm:mb-4 flex items-center justify-between">
          <div className="flex items-center space-x-3">
            <CalendarDaysIcon className="h-8 w-8 md:h-8 md:w-8 sm:h-6 sm:w-6 text-primary" />
            <h1 className="text-3xl md:text-3xl sm:text-2xl font-bold text-foreground">{t('calendar')}</h1>
          </div>
        </div>

        <div className="bg-card border border-border rounded-lg shadow-sm">
          {/* Calendar Header */}
          <div className="p-4 md:p-4 sm:p-3 border-b border-border">
            <div className="flex items-center justify-between">
              <h2 className="text-xl md:text-xl sm:text-lg font-semibold text-foreground">
                {format(currentDate, 'MMMM yyyy')}
              </h2>
              <div className="flex space-x-2">
                <button
                  onClick={() => navigateMonth('prev')}
                  className="p-2 hover:bg-muted rounded-md transition-colors text-muted-foreground hover:text-foreground"
                >
                  <ChevronLeftIcon className="h-5 w-5" />
                </button>
                <button
                  onClick={() => setCurrentDate(new Date())}
                  className="px-3 py-1 text-sm bg-primary text-primary-foreground rounded-md hover:bg-primary/90 transition-colors"
                >
                  {t('today')}
                </button>
                <button
                  onClick={() => navigateMonth('next')}
                  className="p-2 hover:bg-muted rounded-md transition-colors text-muted-foreground hover:text-foreground"
                >
                  <ChevronRightIcon className="h-5 w-5" />
                </button>
              </div>
            </div>
          </div>

          {/* Calendar Grid */}
          <div className="p-4 md:p-4 sm:p-3">
            {/* Week headers */}
            <div className="grid grid-cols-7 gap-1 md:gap-1 sm:gap-0 mb-2">
              {['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'].map(day => (
                <div key={day} className="p-2 md:p-2 sm:p-1 text-center text-sm md:text-sm sm:text-xs font-medium text-muted-foreground">
                  {day}
                </div>
              ))}
            </div>

            {/* Calendar days */}
            <div className="grid grid-cols-7 gap-1 md:gap-1 sm:gap-0">
              {/* Padding days start */}
              {paddingDaysStart.map((_, index) => (
                <div key={`padding-start-${index}`} className="h-24 md:h-24 sm:h-10 p-1 md:p-1 sm:p-0"></div>
              ))}

              {/* Actual calendar days */}
              {calendarDays.map(date => {
                const data = getDayData(date);
                const isSelected = selectedDate && isSameDay(date, selectedDate);
                const isToday = isSameDay(date, new Date());
                const hasTransactions = data && data.transactions.length > 0;

                return (
                  <div
                    key={format(date, 'yyyy-MM-dd')}
                    onClick={() => setSelectedDate(isSelected ? null : date)}
                    className={`h-24 md:h-24 sm:h-10 p-1 md:p-1 sm:p-0 border md:border sm:border-0 rounded-md md:rounded-md sm:rounded-none cursor-pointer transition-all ${
                      isSelected 
                        ? 'border-primary bg-primary/10 md:border-primary md:bg-primary/10 sm:bg-primary/20' 
                        : isToday
                        ? 'border-primary/60 bg-primary/5 md:border-primary/60 md:bg-primary/5 sm:bg-primary/10'
                        : 'border-border hover:border-border/80 hover:bg-muted/50 md:border-border md:hover:border-border/80 md:hover:bg-muted/50 sm:hover:bg-muted/30'
                    }`}
                  >
                    <div className="h-full flex flex-col">
                      {/* Desktop view */}
                      <div className="hidden md:flex md:flex-col md:h-full">
                        <div className="text-sm font-medium text-foreground mb-1">
                          {format(date, 'd')}
                        </div>
                        {hasTransactions && data && (
                          <div className="flex-1 space-y-1">
                            {data.totalIncome > 0 && (
                              <div className="flex items-center text-xs text-green-600 dark:text-green-400">
                                <PlusIcon className="h-3 w-3 mr-1" />
                                {formatCurrency(data.totalIncome)}
                              </div>
                            )}
                            {data.totalExpense > 0 && (
                              <div className="flex items-center text-xs text-red-600 dark:text-red-400">
                                <MinusIcon className="h-3 w-3 mr-1" />
                                {formatCurrency(data.totalExpense)}
                              </div>
                            )}
                            <div className="text-xs text-muted-foreground">
                              {data.transactions.length} {data.transactions.length === 1 ? t('transaction') : t('transactions')}
                            </div>
                          </div>
                        )}
                      </div>

                      {/* Mobile view - compact design */}
                      <div className="md:hidden flex flex-col items-center justify-center h-full relative">
                        <div className="text-sm font-medium text-foreground">
                          {format(date, 'd')}
                        </div>
                        {hasTransactions && data && (
                          <div className="absolute bottom-1 flex space-x-0.5">
                            {data.totalIncome > 0 && (
                              <div className="w-1.5 h-1.5 bg-green-500 rounded-full"></div>
                            )}
                            {data.totalExpense > 0 && (
                              <div className="w-1.5 h-1.5 bg-red-500 rounded-full"></div>
                            )}
                          </div>
                        )}
                      </div>
                    </div>
                  </div>
                );
              })}

              {/* Padding days end */}
              {paddingDaysEnd.map((_, index) => (
                <div key={`padding-end-${index}`} className="h-24 md:h-24 sm:h-10 p-1 md:p-1 sm:p-0"></div>
              ))}
            </div>
          </div>
        </div>

        {/* Selected Date Details */}
        {selectedDate && selectedDateData && (
          <div className="mt-6 bg-card border border-border rounded-lg shadow-sm">
            <div className="p-4 border-b border-border">
              <h3 className="text-lg font-semibold text-foreground">
                {format(selectedDate, 'EEEE, MMMM d, yyyy')}
              </h3>
              <div className="mt-2 flex space-x-6">
                <div className="flex items-center text-green-600 dark:text-green-400">
                  <PlusIcon className="h-4 w-4 mr-1" />
                  <span className="text-sm font-medium">
                    {t('income')}: {formatCurrency(selectedDateData.totalIncome)}
                  </span>
                </div>
                <div className="flex items-center text-red-600 dark:text-red-400">
                  <MinusIcon className="h-4 w-4 mr-1" />
                  <span className="text-sm font-medium">
                    {t('expense')}: {formatCurrency(selectedDateData.totalExpense)}
                  </span>
                </div>
                <div className={`text-sm font-medium ${
                  selectedDateData.netAmount >= 0 ? 'text-green-600 dark:text-green-400' : 'text-red-600 dark:text-red-400'
                }`}>
                  {t('net')}: {selectedDateData.netAmount >= 0 ? '+' : ''}{formatCurrency(selectedDateData.netAmount)}
                </div>
              </div>
            </div>

            <div className="p-4">
              <h4 className="text-sm font-medium text-foreground mb-3">
                {t('transactions')} ({selectedDateData.transactions.length})
              </h4>
              <div className="space-y-2 max-h-60 overflow-y-auto">
                {selectedDateData.transactions.map(transaction => (
                  <div
                    key={transaction.id}
                    onClick={() => handleTransactionClick(transaction)}
                    className="flex items-center justify-between p-3 bg-muted/50 rounded-lg hover:bg-muted cursor-pointer transition-colors"
                  >
                    <div className="flex items-center space-x-3">
                      <div 
                        className="w-8 h-8 rounded-full flex items-center justify-center text-white"
                        style={{ backgroundColor: transaction.categoryColor || '#e5e7eb' }}
                      >
                        {renderCategoryIcon(transaction.categoryName, transaction.type, "w-4 h-4 text-white")}
                      </div>
                      <div>
                        <div className="text-sm font-medium text-foreground">
                          {transaction.description}
                        </div>
                        <div className="text-xs text-muted-foreground">
                          {getCategoryDisplayName(transaction.categoryName)} • {format(new Date(transaction.transactionDate), 'h:mm a')}
                        </div>
                        {transaction.tags && transaction.tags.length > 0 && (
                          <div className="mt-1">
                            <TagList 
                              tags={transaction.tags} 
                              maxVisible={2} 
                              size="sm" 
                              showIcon={false}
                            />
                          </div>
                        )}
                      </div>
                    </div>
                    <div className={`text-sm font-medium ${
                      transaction.type === TransactionType.Income ? 'text-green-600 dark:text-green-400' : 'text-red-600 dark:text-red-400'
                    }`}>
                      {transaction.type === TransactionType.Income ? '+' : '-'}{formatCurrency(transaction.amount, transaction.currency)}
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </div>
        )}

        {loading && (
          <div className="fixed inset-0 bg-black/50 flex items-center justify-center z-50">
            <div className="bg-card border border-border p-6 rounded-lg">
              <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-primary mx-auto mb-4"></div>
              <p className="text-foreground">{t('loading')} calendar data...</p>
            </div>
          </div>
        )}

        {/* Transaction Detail Modal */}
        <TransactionDetail
          transaction={selectedTransaction || undefined}
          isOpen={isViewModalOpen}
          onClose={handleCloseModals}
          onEdit={handleEditTransaction}
          onDelete={handleDeleteTransaction}
        />

        {/* Edit Transaction Modal */}
        <EditTransactionModal
          isOpen={isEditModalOpen}
          onClose={handleCloseModals}
          transaction={selectedTransaction || undefined}
          onSubmit={handleUpdateTransaction}
          isSubmitting={isSubmitting}
        />
      </div>
    </MainLayout>
  );
};

export default CalendarPage;