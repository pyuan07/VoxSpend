/**
 * Recurring Transactions List Component
 * Displays a paginated list of recurring transactions with filtering and actions
 */

import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useRecurringTransactionStore } from '../../stores/recurringTransactionStore';
import { RecurringTransactionItem } from './RecurringTransactionItem';
import { RecurringTransactionFilters } from './RecurringTransactionFilters';
import { RecurringTransactionModal } from './RecurringTransactionModal';
import { RecurringTransaction, RecurringTransactionFilter } from '../../types';
import { Card, CardContent, CardHeader, CardTitle } from '../ui/card';
import { Button } from '../ui/button';
import { LoadingState } from '../ui/loading-state';
import { ErrorState } from '../ui/error-state';
import {
  Plus,
  Calendar,
  Filter,
  MoreVertical,
  Download,
  Upload,
} from 'lucide-react';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '../ui/dropdown-menu';

interface RecurringTransactionsListProps {
  showFilters?: boolean;
  showActions?: boolean;
  title?: string;
  emptyMessage?: string;
  className?: string;
}

export const RecurringTransactionsList: React.FC<RecurringTransactionsListProps> = ({
  showFilters = true,
  showActions = true,
  title,
  emptyMessage,
  className = '',
}) => {
  const { t } = useTranslation();
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [showEditModal, setShowEditModal] = useState(false);
  const [selectedTransaction, setSelectedTransaction] = useState<RecurringTransaction | null>(null);
  const [showFiltersPanel, setShowFiltersPanel] = useState(false);

  const {
    recurringTransactions,
    isLoading,
    error,
    filter,
    pagination,
    fetchRecurringTransactions,
    pauseRecurringTransaction,
    resumeRecurringTransaction,
    setFilter,
    setSelectedRecurringTransaction,
    clearError,
  } = useRecurringTransactionStore();

  // Fetch data on component mount and when filter changes
  useEffect(() => {
    fetchRecurringTransactions();
  }, [fetchRecurringTransactions, filter]);

  const handleTransactionClick = (transaction: RecurringTransaction) => {
    setSelectedTransaction(transaction);
    setSelectedRecurringTransaction(transaction);
    setShowEditModal(true);
  };

  const handlePause = async (id: number) => {
    try {
      await pauseRecurringTransaction(id);
    } catch (error) {
      console.error('Failed to pause recurring transaction:', error);
    }
  };

  const handleResume = async (id: number) => {
    try {
      await resumeRecurringTransaction(id);
    } catch (error) {
      console.error('Failed to resume recurring transaction:', error);
    }
  };

  const handlePageChange = (newPage: number) => {
    setFilter({ pageNumber: newPage });
  };

  const handleFilterChange = (newFilter: Partial<RecurringTransactionFilter>) => {
    setFilter(newFilter);
  };

  const handleCreateSuccess = () => {
    setShowCreateModal(false);
    fetchRecurringTransactions();
  };

  const handleEditSuccess = () => {
    setShowEditModal(false);
    setSelectedTransaction(null);
    setSelectedRecurringTransaction(null);
    fetchRecurringTransactions();
  };

  const handleCloseModal = () => {
    setShowEditModal(false);
    setShowCreateModal(false);
    setSelectedTransaction(null);
    setSelectedRecurringTransaction(null);
  };

  if (error) {
    return (
      <ErrorState
        message={error}
        onRetry={() => {
          clearError();
          fetchRecurringTransactions();
        }}
      />
    );
  }

  return (
    <div className={`space-y-6 ${className}`}>
      {/* Header - Mobile responsive */}
      <Card>
        <CardHeader className="flex flex-col space-y-3 sm:flex-row sm:items-center sm:justify-between sm:space-y-0 p-4 sm:p-6">
          <CardTitle className="flex items-center space-x-2">
            <Calendar className="w-4 h-4 sm:w-5 sm:h-5" />
            <span className="text-lg sm:text-xl">{title || t('recurring_transactions')}</span>
            {pagination.totalCount > 0 && (
              <span className="text-xs sm:text-sm font-normal text-muted-foreground">
                ({pagination.totalCount})
              </span>
            )}
          </CardTitle>

          {showActions && (
            <div className="flex items-center space-x-2 overflow-x-auto pb-2 sm:pb-0">
              {showFilters && (
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => setShowFiltersPanel(!showFiltersPanel)}
                  className="flex items-center space-x-1 text-xs sm:text-sm whitespace-nowrap"
                >
                  <Filter className="w-3 h-3 sm:w-4 sm:h-4" />
                  <span className="hidden sm:inline">{t('filter')}</span>
                </Button>
              )}

              <Button
                onClick={() => setShowCreateModal(true)}
                size="sm"
                className="flex items-center space-x-1 text-xs sm:text-sm whitespace-nowrap"
              >
                <Plus className="w-3 h-3 sm:w-4 sm:h-4" />
                <span className="hidden sm:inline">{t('createRecurringTransaction')}</span>
                <span className="sm:hidden">{t('create')}</span>
              </Button>

              <DropdownMenu>
                <DropdownMenuTrigger asChild>
                  <Button variant="outline" size="sm">
                    <MoreVertical className="w-3 h-3 sm:w-4 sm:h-4" />
                  </Button>
                </DropdownMenuTrigger>
                <DropdownMenuContent align="end">
                  <DropdownMenuItem>
                    <Download className="w-4 h-4 mr-2" />
                    {t('export')}
                  </DropdownMenuItem>
                  <DropdownMenuItem>
                    <Upload className="w-4 h-4 mr-2" />
                    {t('import')}
                  </DropdownMenuItem>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem>
                    <Calendar className="w-4 h-4 mr-2" />
                    {t('bulkEdit')}
                  </DropdownMenuItem>
                </DropdownMenuContent>
              </DropdownMenu>
            </div>
          )}
        </CardHeader>

        {showFiltersPanel && showFilters && (
          <CardContent className="pt-0">
            <RecurringTransactionFilters
              filter={filter}
              onFilterChange={handleFilterChange}
            />
          </CardContent>
        )}
      </Card>

      {/* Loading State */}
      {isLoading && <LoadingState message={t('loading')} />}

      {/* Empty State */}
      {!isLoading && recurringTransactions.length === 0 && (
        <Card>
          <CardContent className="py-12">
            <div className="text-center">
              <Calendar className="w-12 h-12 mx-auto text-muted-foreground mb-4" />
              <h3 className="text-lg font-medium text-foreground mb-2">
                {emptyMessage || t('noRecurringTransactions')}
              </h3>
              <p className="text-muted-foreground mb-6">
                {t('createFirstRecurringTransaction')}
              </p>
              <Button
                onClick={() => setShowCreateModal(true)}
                className="flex items-center space-x-2"
              >
                <Plus className="w-4 h-4" />
                <span>{t('createRecurringTransaction')}</span>
              </Button>
            </div>
          </CardContent>
        </Card>
      )}

      {/* Transactions List - Grid Layout */}
      {!isLoading && recurringTransactions.length > 0 && (
        <div className="space-y-6">
          <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-6">
            {recurringTransactions.map((transaction) => (
              <RecurringTransactionItem
                key={transaction.id}
                recurringTransaction={transaction}
                onClick={handleTransactionClick}
                onPause={handlePause}
                onResume={handleResume}
                variant="compact"
                showActions={showActions}
              />
            ))}
          </div>

          {/* Pagination - Mobile responsive */}
          {pagination.totalPages > 1 && (
            <Card>
              <CardContent className="py-3 sm:py-4">
                <div className="flex flex-col space-y-3 sm:flex-row sm:items-center sm:justify-between sm:space-y-0">
                  <div className="text-xs sm:text-sm text-muted-foreground text-center sm:text-left">
                    {t('showing')} {(pagination.pageNumber - 1) * pagination.pageSize + 1}-{Math.min(pagination.pageNumber * pagination.pageSize, pagination.totalCount)} {t('of')} {pagination.totalCount} {t('results')}
                  </div>

                  <div className="flex items-center justify-center space-x-2">
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => handlePageChange(pagination.pageNumber - 1)}
                      disabled={pagination.pageNumber === 1}
                      className="text-xs sm:text-sm"
                    >
                      <span className="sm:hidden">‹</span>
                      <span className="hidden sm:inline">{t('previous')}</span>
                    </Button>

                    <span className="text-xs sm:text-sm text-foreground px-2">
                      {pagination.pageNumber} {t('of')} {pagination.totalPages}
                    </span>

                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => handlePageChange(pagination.pageNumber + 1)}
                      disabled={pagination.pageNumber === pagination.totalPages}
                      className="text-xs sm:text-sm"
                    >
                      <span className="sm:hidden">›</span>
                      <span className="hidden sm:inline">{t('next')}</span>
                    </Button>
                  </div>
                </div>
              </CardContent>
            </Card>
          )}
        </div>
      )}

      {/* Create Modal */}
      {showCreateModal && (
        <RecurringTransactionModal
          isOpen={showCreateModal}
          onClose={handleCloseModal}
          onSuccess={handleCreateSuccess}
          mode="create"
        />
      )}

      {/* Edit Modal */}
      {showEditModal && selectedTransaction && (
        <RecurringTransactionModal
          isOpen={showEditModal}
          onClose={handleCloseModal}
          onSuccess={handleEditSuccess}
          mode="edit"
          recurringTransaction={selectedTransaction}
        />
      )}
    </div>
  );
};