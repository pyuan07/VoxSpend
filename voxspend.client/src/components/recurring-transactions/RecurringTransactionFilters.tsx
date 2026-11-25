/**
 * Recurring Transaction Filters Component
 * Provides filtering options for recurring transactions
 */

import React from 'react';
import { useTranslation } from 'react-i18next';
import {
  RecurringTransactionFilter,
  RecurringTransactionStatus,
  RecurrencePattern,
  TransactionType,
} from '../../types';
import { Button } from '../ui/button';
import { Input } from '../ui/input';
import { Label } from '../ui/label';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '../ui/select';
import { DatePicker } from '../ui/date-picker';
import { X, Filter } from 'lucide-react';
import { useCategoryStore } from '../../stores/categoryStore';
import { useAccountStore } from '../../stores/accountStore';

interface RecurringTransactionFiltersProps {
  filter: RecurringTransactionFilter;
  onFilterChange: (filter: Partial<RecurringTransactionFilter>) => void;
  className?: string;
}

export const RecurringTransactionFilters: React.FC<RecurringTransactionFiltersProps> = ({
  filter,
  onFilterChange,
  className = '',
}) => {
  const { t } = useTranslation();
  const { categories } = useCategoryStore();
  const { accounts } = useAccountStore();

  // Helper function to get status options
  const getStatusOptions = () => [
    { value: '', label: t('all') },
    { value: RecurringTransactionStatus.Active.toString(), label: t('active') },
    { value: RecurringTransactionStatus.Paused.toString(), label: t('paused') },
    { value: RecurringTransactionStatus.Completed.toString(), label: t('completed') },
    { value: RecurringTransactionStatus.Cancelled.toString(), label: t('cancelled') },
  ];

  // Helper function to get pattern options
  const getPatternOptions = () => [
    { value: '', label: t('all') },
    { value: RecurrencePattern.Daily.toString(), label: t('daily') },
    { value: RecurrencePattern.Weekly.toString(), label: t('weekly') },
    { value: RecurrencePattern.Monthly.toString(), label: t('monthly') },
    { value: RecurrencePattern.Quarterly.toString(), label: t('quarterly') },
    { value: RecurrencePattern.Annually.toString(), label: t('annually') },
  ];

  // Helper function to get transaction type options
  const getTypeOptions = () => [
    { value: '', label: t('all') },
    { value: TransactionType.Expense.toString(), label: t('expense') },
    { value: TransactionType.Income.toString(), label: t('income') },
  ];

  const handleFilterChange = (field: keyof RecurringTransactionFilter, value: string | undefined) => {
    onFilterChange({ [field]: value === '' ? undefined : value } as Partial<RecurringTransactionFilter>);
  };

  const handleClearFilters = () => {
    onFilterChange({
      status: undefined,
      type: undefined,
      categoryId: undefined,
      accountId: undefined,
      pattern: undefined,
      startDate: undefined,
      endDate: undefined,
      searchTerm: '',
    });
  };

  // Check if any filters are active
  const hasActiveFilters = !!(
    filter.status !== undefined ||
    filter.type !== undefined ||
    filter.categoryId ||
    filter.accountId ||
    filter.pattern !== undefined ||
    filter.startDate ||
    filter.endDate ||
    filter.searchTerm
  );

  return (
    <div className={`space-y-4 ${className}`}>
      <div className="flex items-center justify-between">
        <div className="flex items-center space-x-2">
          <Filter className="w-4 h-4 text-muted-foreground" />
          <Label className="text-sm font-medium">
            {t('filter')}
          </Label>
        </div>
        {hasActiveFilters && (
          <Button
            variant="ghost"
            size="sm"
            onClick={handleClearFilters}
            className="flex items-center space-x-1 text-muted-foreground hover:text-foreground"
          >
            <X className="w-4 h-4" />
            <span>{t('clearFilters')}</span>
          </Button>
        )}
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4">
        {/* Search Term */}
        <div className="space-y-2">
          <Label htmlFor="searchTerm" className="text-sm">
            {t('search')}
          </Label>
          <Input
            id="searchTerm"
            type="text"
            placeholder={t('searchTransactions')}
            value={filter.searchTerm || ''}
            onChange={(e) => handleFilterChange('searchTerm', e.target.value)}
          />
        </div>

        {/* Status Filter */}
        <div className="space-y-2">
          <Label className="text-sm">{t('statusFilter')}</Label>
          <Select
            value={filter.status?.toString() || ''}
            onValueChange={(value) => handleFilterChange('status', value)}
          >
            <SelectTrigger>
              <SelectValue placeholder={t('allStatuses')} />
            </SelectTrigger>
            <SelectContent>
              {getStatusOptions().map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* Transaction Type Filter */}
        <div className="space-y-2">
          <Label className="text-sm">{t('type')}</Label>
          <Select
            value={filter.type?.toString() || ''}
            onValueChange={(value) => handleFilterChange('type', value)}
          >
            <SelectTrigger>
              <SelectValue placeholder={t('selectType')} />
            </SelectTrigger>
            <SelectContent>
              {getTypeOptions().map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* Pattern Filter */}
        <div className="space-y-2">
          <Label className="text-sm">{t('recurrencePattern')}</Label>
          <Select
            value={filter.pattern?.toString() || ''}
            onValueChange={(value) => handleFilterChange('pattern', value)}
          >
            <SelectTrigger>
              <SelectValue placeholder={t('selectPattern')} />
            </SelectTrigger>
            <SelectContent>
              {getPatternOptions().map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* Category Filter */}
        <div className="space-y-2">
          <Label className="text-sm">{t('category')}</Label>
          <Select
            value={filter.categoryId?.toString() || ''}
            onValueChange={(value) => handleFilterChange('categoryId', value)}
          >
            <SelectTrigger>
              <SelectValue placeholder={t('selectCategory')} />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="">{t('all')}</SelectItem>
              {categories.map((category) => (
                <SelectItem key={category.id} value={category.id.toString()}>
                  <div className="flex items-center space-x-2">
                    <span
                      className="w-3 h-3 rounded-full"
                      style={{ backgroundColor: category.color }}
                    />
                    <span>{category.name}</span>
                  </div>
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* Account Filter */}
        <div className="space-y-2">
          <Label className="text-sm">{t('account')}</Label>
          <Select
            value={filter.accountId?.toString() || ''}
            onValueChange={(value) => handleFilterChange('accountId', value)}
          >
            <SelectTrigger>
              <SelectValue placeholder={t('selectAccount')} />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="">{t('all')}</SelectItem>
              {accounts.map((account) => (
                <SelectItem key={account.id} value={account.id.toString()}>
                  <div className="flex items-center space-x-2">
                    <span
                      className="w-3 h-3 rounded-full"
                      style={{ backgroundColor: account.color }}
                    />
                    <span>{account.name}</span>
                  </div>
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* Start Date Filter */}
        <div className="space-y-2">
          <Label className="text-sm">{t('startDate')}</Label>
          <DatePicker
            date={filter.startDate ? new Date(filter.startDate) : undefined}
            onSelect={(date) => handleFilterChange('startDate', date?.toISOString().split('T')[0])}
          />
        </div>

        {/* End Date Filter */}
        <div className="space-y-2">
          <Label className="text-sm">{t('endDate')}</Label>
          <DatePicker
            date={filter.endDate ? new Date(filter.endDate) : undefined}
            onSelect={(date) => handleFilterChange('endDate', date?.toISOString().split('T')[0])}
          />
        </div>
      </div>

      {/* Active Filters Summary */}
      {hasActiveFilters && (
        <div className="flex flex-wrap gap-2 mt-4 pt-4 border-t">
          <span className="text-sm text-muted-foreground mr-2">
            {t('activeFilters')}:
          </span>
          
          {filter.status !== undefined && (
            <div className="flex items-center space-x-1 px-2 py-1 bg-primary/15 text-primary rounded-full text-xs">
              <span>{t('statusFilter')}: {getStatusOptions().find(o => o.value === filter.status?.toString())?.label}</span>
              <button
                onClick={() => handleFilterChange('status', undefined)}
                className="hover:bg-primary/20 rounded-full p-0.5"
              >
                <X className="w-3 h-3" />
              </button>
            </div>
          )}

          {filter.type !== undefined && (
            <div className="flex items-center space-x-1 px-2 py-1 bg-success/15 text-success rounded-full text-xs">
              <span>{t('type')}: {getTypeOptions().find(o => o.value === filter.type?.toString())?.label}</span>
              <button
                onClick={() => handleFilterChange('type', undefined)}
                className="hover:bg-success/20 rounded-full p-0.5"
              >
                <X className="w-3 h-3" />
              </button>
            </div>
          )}

          {filter.pattern !== undefined && (
            <div className="flex items-center space-x-1 px-2 py-1 bg-accent text-accent-foreground rounded-full text-xs">
              <span>{t('recurrencePattern')}: {getPatternOptions().find(o => o.value === filter.pattern?.toString())?.label}</span>
              <button
                onClick={() => handleFilterChange('pattern', undefined)}
                className="hover:bg-accent/70 rounded-full p-0.5"
              >
                <X className="w-3 h-3" />
              </button>
            </div>
          )}

          {filter.searchTerm && (
            <div className="flex items-center space-x-1 px-2 py-1 bg-muted text-foreground rounded-full text-xs">
              <span>"{filter.searchTerm}"</span>
              <button
                onClick={() => handleFilterChange('searchTerm', '')}
                className="hover:bg-secondary rounded-full p-0.5"
              >
                <X className="w-3 h-3" />
              </button>
            </div>
          )}
        </div>
      )}
    </div>
  );
};