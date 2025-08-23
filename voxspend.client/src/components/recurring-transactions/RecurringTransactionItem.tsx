/**
 * Reusable Recurring Transaction Item Component
 * Displays a single recurring transaction in a consistent format across different views
 */

import React from 'react';
import { format } from 'date-fns';
import {
  RecurringTransaction,
  RecurringTransactionStatus,
  RecurrencePattern,
  TransactionType,
} from '../../types';
import { renderIcon } from '../../lib/iconRenderer';
import { Card, CardContent } from '../ui/card';
import { Badge } from '../ui/badge';
import { formatCrossCurrencyDisplay } from '../../lib/currencyDisplay';
import { useTranslation } from 'react-i18next';
import {
  Calendar,
  Clock,
  Pause,
  Play,
  CheckCircle,
  XCircle,
  RotateCcw,
  AlertCircle,
} from 'lucide-react';
import { Button } from '../ui/button';

interface RecurringTransactionItemProps {
  recurringTransaction: RecurringTransaction;
  onClick?: (recurringTransaction: RecurringTransaction) => void;
  onPause?: (id: number) => void;
  onResume?: (id: number) => void;
  showNextExecution?: boolean;
  showLastExecution?: boolean;
  showActions?: boolean;
  className?: string;
  variant?: 'default' | 'compact' | 'detailed';
}

export const RecurringTransactionItem: React.FC<RecurringTransactionItemProps> = ({
  recurringTransaction,
  onClick,
  onPause,
  onResume,
  showNextExecution = true,
  showLastExecution = false,
  showActions = true,
  className = '',
  variant = 'default',
}) => {
  const { t } = useTranslation();

  // Helper function to get status color and icon
  const getStatusDisplay = (status: RecurringTransactionStatus) => {
    switch (status) {
      case RecurringTransactionStatus.Active:
        return {
          color: 'bg-green-100 text-green-800 hover:bg-green-200',
          icon: <Play className="w-3 h-3" />,
          label: t('active'),
        };
      case RecurringTransactionStatus.Paused:
        return {
          color: 'bg-yellow-100 text-yellow-800 hover:bg-yellow-200',
          icon: <Pause className="w-3 h-3" />,
          label: t('paused'),
        };
      case RecurringTransactionStatus.Expired:
        return {
          color: 'bg-orange-100 text-orange-800 hover:bg-orange-200',
          icon: <AlertCircle className="w-3 h-3" />,
          label: t('expired'),
        };
      case RecurringTransactionStatus.Cancelled:
        return {
          color: 'bg-red-100 text-red-800 hover:bg-red-200',
          icon: <XCircle className="w-3 h-3" />,
          label: t('cancelled'),
        };
      case RecurringTransactionStatus.Completed:
        return {
          color: 'bg-blue-100 text-blue-800 hover:bg-blue-200',
          icon: <CheckCircle className="w-3 h-3" />,
          label: t('completed'),
        };
      default:
        return {
          color: 'bg-gray-100 text-gray-800 hover:bg-gray-200',
          icon: <AlertCircle className="w-3 h-3" />,
          label: t('unknown'),
        };
    }
  };

  // Helper function to get pattern display
  const getPatternDisplay = (pattern: RecurrencePattern, interval: number) => {
    switch (pattern) {
      case RecurrencePattern.Monthly:
        return interval === 1
          ? t('monthly')
          : `${t('every')} ${interval} ${t('months')}`;
      case RecurrencePattern.Quarterly:
        return t('quarterly');
      case RecurrencePattern.SemiAnnually:
        return t('semiAnnually');
      case RecurrencePattern.Annually:
        return t('annually');
      case RecurrencePattern.Custom:
        return `${t('custom')} (${interval} ${t('days')})`;
      default:
        return t('unknown');
    }
  };

  // Helper function to format currency amount
  const formatAmount = (amount: number, currency: string) => {
    const display = formatCrossCurrencyDisplay(amount, currency, null, null, null);
    return display.primary;
  };

  const statusDisplay = getStatusDisplay(recurringTransaction.status);
  const isExpense = recurringTransaction.type === TransactionType.Expense;

  const handleCardClick = () => {
    if (onClick) {
      onClick(recurringTransaction);
    }
  };

  const handlePauseResume = (e: React.MouseEvent) => {
    e.stopPropagation();
    if (recurringTransaction.status === RecurringTransactionStatus.Active) {
      onPause?.(recurringTransaction.id);
    } else if (recurringTransaction.status === RecurringTransactionStatus.Paused) {
      onResume?.(recurringTransaction.id);
    }
  };

  if (variant === 'compact') {
    return (
      <Card
        className={`cursor-pointer hover:shadow-md transition-all duration-200 ${className}`}
        onClick={handleCardClick}
      >
        <CardContent className="p-3">
          <div className="flex items-center justify-between gap-3">
            <div className="flex items-center space-x-3 flex-1 min-w-0">
              {/* Category Icon */}
              <div
                className="w-8 h-8 rounded-full flex items-center justify-center text-white text-sm font-semibold flex-shrink-0"
                style={{ backgroundColor: recurringTransaction.categoryColor ?? '#9CA3AF' }}
              >
                {renderIcon(recurringTransaction.categoryIcon ?? '', recurringTransaction.type, 'w-4 h-4')}
              </div>

              {/* Transaction Details */}
              <div className="flex-1 min-w-0">
                <div className="flex items-center space-x-2 flex-wrap">
                  <h3 className="font-medium text-gray-900 truncate">
                    {recurringTransaction.name}
                  </h3>
                  <Badge className={`${statusDisplay.color} flex items-center space-x-1 text-xs`}>
                    {statusDisplay.icon}
                    <span className="text-xs">{statusDisplay.label}</span>
                  </Badge>
                </div>
                <p className="text-sm text-gray-500 truncate">
                  {getPatternDisplay(recurringTransaction.pattern, recurringTransaction.recurrenceInterval)}
                </p>
                <p className="text-xs text-gray-400">
                  {recurringTransaction.categoryName || t('unknown')}
                </p>
              </div>
            </div>

            {/* Amount - Stack on mobile */}
            <div className="text-right flex-shrink-0">
              <p className={`font-semibold text-sm sm:text-base ${isExpense ? 'text-red-600' : 'text-green-600'}`}>
                {isExpense ? '-' : '+'}{formatAmount(recurringTransaction.amount, recurringTransaction.currency)}
              </p>
              {showNextExecution && recurringTransaction.nextExecutionDate && (
                <p className="text-xs text-gray-500">
                  {format(new Date(recurringTransaction.nextExecutionDate), 'MMM dd')}
                </p>
              )}
            </div>
          </div>
        </CardContent>
      </Card>
    );
  }

  return (
    <Card
      className={`cursor-pointer hover:shadow-md transition-all duration-200 ${className}`}
      onClick={handleCardClick}
    >
      <CardContent className="p-4">
        {/* Mobile-first layout */}
        <div className="space-y-4 sm:space-y-0 sm:flex sm:items-start sm:justify-between">
          <div className="flex items-start space-x-4 flex-1">
            {/* Category Icon */}
            <div
              className="w-10 h-10 sm:w-12 sm:h-12 rounded-full flex items-center justify-center text-white text-lg font-semibold flex-shrink-0"
              style={{ backgroundColor: recurringTransaction.categoryColor ?? '#9CA3AF' }}
            >
              {renderIcon(recurringTransaction.categoryIcon ?? '', recurringTransaction.type, 'w-6 h-6')}
            </div>

            {/* Transaction Details */}
            <div className="flex-1 min-w-0">
              <div className="flex items-center space-x-2 mb-1 flex-wrap">
                <h3 className="font-semibold text-gray-900 truncate">
                  {recurringTransaction.name}
                </h3>
                <Badge className={`${statusDisplay.color} flex items-center space-x-1`}>
                  {statusDisplay.icon}
                  <span className="text-xs sm:text-sm">{statusDisplay.label}</span>
                </Badge>
              </div>

              <p className="text-gray-600 mb-1 line-clamp-2 text-sm">
                {recurringTransaction.description}
              </p>

              {/* Category display - mobile friendly */}
              <p className="text-sm text-gray-500 mb-2">
                <span className="font-medium">{t('category')}:</span> {recurringTransaction.categoryName || t('unknown')}
              </p>

              <div className="flex flex-wrap items-center gap-2 sm:gap-4 text-xs sm:text-sm text-gray-500">
                <div className="flex items-center space-x-1">
                  <RotateCcw className="w-3 h-3 sm:w-4 sm:h-4" />
                  <span>{getPatternDisplay(recurringTransaction.pattern, recurringTransaction.recurrenceInterval)}</span>
                </div>

                {showNextExecution && recurringTransaction.nextExecutionDate && (
                  <div className="flex items-center space-x-1">
                    <Calendar className="w-3 h-3 sm:w-4 sm:h-4" />
                    <span className="hidden sm:inline">{t('nextExecution')}: </span>
                    <span>{format(new Date(recurringTransaction.nextExecutionDate), 'MMM dd, yyyy')}</span>
                  </div>
                )}

                {showLastExecution && recurringTransaction.lastExecutedDate && (
                  <div className="flex items-center space-x-1">
                    <Clock className="w-3 h-3 sm:w-4 sm:h-4" />
                    <span className="hidden sm:inline">{t('lastExecution')}: </span>
                    <span>{format(new Date(recurringTransaction.lastExecutedDate), 'MMM dd, yyyy')}</span>
                  </div>
                )}

                <div className="flex items-center space-x-1">
                  <span>
                    {t('executionCount')}: {recurringTransaction.executionCount}
                  </span>
                </div>
              </div>

              {recurringTransaction.requiresApproval && (
                <div className="mt-2">
                  <Badge variant="outline" className="text-orange-600 border-orange-600 text-xs">
                    <AlertCircle className="w-3 h-3 mr-1" />
                    {t('requiresApproval')}
                  </Badge>
                </div>
              )}
            </div>
          </div>

          {/* Amount and Actions - Mobile responsive */}
          <div className="flex justify-between items-center sm:flex-col sm:items-end sm:space-y-3">
            <div className="text-left sm:text-right">
              <p className={`text-xl sm:text-2xl font-bold ${isExpense ? 'text-red-600' : 'text-green-600'}`}>
                {isExpense ? '-' : '+'}{formatAmount(recurringTransaction.amount, recurringTransaction.currency)}
              </p>
            </div>

            {showActions && (
              <div className="flex space-x-2">
                {(recurringTransaction.status === RecurringTransactionStatus.Active ||
                  recurringTransaction.status === RecurringTransactionStatus.Paused) && (
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={handlePauseResume}
                    className="flex items-center space-x-1 text-xs sm:text-sm"
                  >
                    {recurringTransaction.status === RecurringTransactionStatus.Active ? (
                      <>
                        <Pause className="w-3 h-3 sm:w-4 sm:h-4" />
                        <span className="hidden sm:inline">{t('pause')}</span>
                      </>
                    ) : (
                      <>
                        <Play className="w-3 h-3 sm:w-4 sm:h-4" />
                        <span className="hidden sm:inline">{t('resume')}</span>
                      </>
                    )}
                  </Button>
                )}
              </div>
            )}
          </div>
        </div>

        {recurringTransaction.notes && variant === 'detailed' && (
          <div className="mt-3 p-2 bg-gray-50 rounded text-sm text-gray-600">
            {recurringTransaction.notes}
          </div>
        )}
      </CardContent>
    </Card>
  );
};