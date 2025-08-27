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
      case RecurrencePattern.Daily:
        return interval === 1
          ? t('daily')
          : `${t('every')} ${interval} ${t('days')}`;
      case RecurrencePattern.Weekly:
        return interval === 1
          ? t('weekly')
          : `${t('every')} ${interval} ${t('weeks')}`;
      case RecurrencePattern.Monthly:
        return interval === 1
          ? t('monthly')
          : `${t('every')} ${interval} ${t('months')}`;
      case RecurrencePattern.Quarterly:
        return interval === 1
          ? t('quarterly')
          : `${t('every')} ${interval} ${t('quarters')}`;
      case RecurrencePattern.Annually:
        return interval === 1
          ? t('annually')
          : `${t('every')} ${interval} ${t('years')}`;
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

  const handleStatusClick = (e: React.MouseEvent) => {
    e.stopPropagation();
    if (recurringTransaction.status === RecurringTransactionStatus.Active) {
      onPause?.(recurringTransaction.id);
    } else if (recurringTransaction.status === RecurringTransactionStatus.Paused) {
      onResume?.(recurringTransaction.id);
    }
  };

  const canToggleStatus = recurringTransaction.status === RecurringTransactionStatus.Active || 
                         recurringTransaction.status === RecurringTransactionStatus.Paused;

  if (variant === 'compact') {
    return (
      <Card
        className={`cursor-pointer hover:shadow-lg transition-all duration-300 border-l-4 ${isExpense ? 'border-l-red-500' : 'border-l-green-500'} h-full ${className}`}
        onClick={handleCardClick}
      >
        <CardContent className="p-5">
          <div className="space-y-4">
            {/* Header with Icon and Status */}
            <div className="flex items-start justify-between">
              <div
                className="w-12 h-12 rounded-xl flex items-center justify-center text-white shadow-sm flex-shrink-0"
                style={{ backgroundColor: recurringTransaction.categoryColor ?? '#6366f1' }}
              >
                {renderIcon(recurringTransaction.categoryIcon ?? '', recurringTransaction.type, 'w-6 h-6')}
              </div>
              
              {/* Clickable Status Badge */}
              <Badge 
                className={`${statusDisplay.color} flex items-center space-x-1.5 px-3 py-1.5 cursor-pointer transition-all duration-200 ${
                  canToggleStatus ? 'hover:scale-105 hover:shadow-md' : ''
                }`}
                onClick={canToggleStatus ? handleStatusClick : undefined}
                title={canToggleStatus ? 
                  (recurringTransaction.status === RecurringTransactionStatus.Active ? 'Click to pause' : 'Click to resume') 
                  : undefined
                }
              >
                {statusDisplay.icon}
                <span className="font-semibold text-xs">{statusDisplay.label}</span>
              </Badge>
            </div>

            {/* Transaction Name and Amount */}
            <div>
              <h3 className="font-bold text-lg text-gray-900 mb-1 line-clamp-2 leading-tight">
                {recurringTransaction.name}
              </h3>
              <p className={`font-bold text-2xl ${isExpense ? 'text-red-600' : 'text-green-600'} mb-2`}>
                {isExpense ? '-' : '+'}{formatAmount(recurringTransaction.amount, recurringTransaction.currency)}
              </p>
            </div>

            {/* Pattern and Category */}
            <div className="space-y-2">
              <div className="flex items-center space-x-2 text-sm">
                <RotateCcw className="w-4 h-4 text-blue-500 flex-shrink-0" />
                <span className="font-medium text-blue-600 truncate">
                  {getPatternDisplay(recurringTransaction.pattern, recurringTransaction.recurrenceInterval)}
                </span>
              </div>
              
              <div className="flex items-center justify-between text-sm text-gray-500">
                <span className="truncate">{recurringTransaction.categoryName || t('unknown')}</span>
                <span className="text-xs">{recurringTransaction.executionCount}x</span>
              </div>
            </div>

            {/* Next Execution Date */}
            {showNextExecution && recurringTransaction.nextExecutionDate && (
              <div className="flex items-center space-x-2 text-sm bg-gray-50 rounded-lg px-3 py-2">
                <Calendar className="w-4 h-4 text-green-500 flex-shrink-0" />
                <span className="text-gray-600 font-medium">
                  {format(new Date(recurringTransaction.nextExecutionDate), 'MMM dd, yyyy')}
                </span>
              </div>
            )}

            {/* Requires Approval Indicator */}
            {recurringTransaction.requiresApproval && (
              <div className="flex items-center space-x-2 text-xs bg-orange-50 text-orange-700 rounded-lg px-3 py-2">
                <AlertCircle className="w-4 h-4 flex-shrink-0" />
                <span className="font-medium">{t('requiresApproval')}</span>
              </div>
            )}
          </div>
        </CardContent>
      </Card>
    );
  }

  return (
    <Card
      className={`cursor-pointer hover:shadow-lg transition-all duration-300 border-l-4 ${isExpense ? 'border-l-red-500' : 'border-l-green-500'} ${className}`}
      onClick={handleCardClick}
    >
      <CardContent className="p-6">
        {/* Main Content */}
        <div className="space-y-4">
          <div className="flex items-start justify-between">
            <div className="flex items-start space-x-4 flex-1">
              {/* Category Icon - Larger and more prominent */}
              <div
                className="w-16 h-16 rounded-xl flex items-center justify-center text-white shadow-lg flex-shrink-0"
                style={{ backgroundColor: recurringTransaction.categoryColor ?? '#6366f1' }}
              >
                {renderIcon(recurringTransaction.categoryIcon ?? '', recurringTransaction.type, 'w-8 h-8')}
              </div>

              {/* Transaction Details */}
              <div className="flex-1 min-w-0">
                {/* Title and Status */}
                <div className="flex items-start justify-between mb-2">
                  <div className="flex-1">
                    <h3 className="font-bold text-xl text-gray-900 mb-1 leading-tight">
                      {recurringTransaction.name}
                    </h3>
                    <p className="text-gray-600 text-sm leading-relaxed">
                      {recurringTransaction.description}
                    </p>
                  </div>
                  
                  {/* Status Badge - More prominent */}
                  <Badge className={`${statusDisplay.color} flex items-center space-x-2 px-3 py-1.5 ml-4`}>
                    {statusDisplay.icon}
                    <span className="font-semibold">{statusDisplay.label}</span>
                  </Badge>
                </div>

                {/* Amount - Very prominent */}
                <div className="mb-3">
                  <p className={`text-3xl font-bold ${isExpense ? 'text-red-600' : 'text-green-600'}`}>
                    {isExpense ? '-' : '+'}{formatAmount(recurringTransaction.amount, recurringTransaction.currency)}
                  </p>
                </div>

                {/* Category */}
                <div className="mb-3">
                  <span className="inline-flex items-center px-2.5 py-1 rounded-full text-sm font-medium bg-gray-100 text-gray-800">
                    {recurringTransaction.categoryName || t('unknown')}
                  </span>
                </div>
              </div>
            </div>
          </div>

          {/* Pattern and Schedule Info */}
          <div className="bg-gradient-to-r from-blue-50 to-indigo-50 rounded-lg p-4">
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
              {/* Pattern */}
              <div className="flex items-center space-x-2">
                <RotateCcw className="w-5 h-5 text-blue-500" />
                <div>
                  <p className="text-xs font-medium text-gray-600 uppercase tracking-wide">{t('frequency')}</p>
                  <p className="font-semibold text-blue-700">
                    {getPatternDisplay(recurringTransaction.pattern, recurringTransaction.recurrenceInterval)}
                  </p>
                </div>
              </div>

              {/* Next Execution */}
              {showNextExecution && recurringTransaction.nextExecutionDate && (
                <div className="flex items-center space-x-2">
                  <Calendar className="w-5 h-5 text-green-500" />
                  <div>
                    <p className="text-xs font-medium text-gray-600 uppercase tracking-wide">{t('nextExecution')}</p>
                    <p className="font-semibold text-green-700">
                      {format(new Date(recurringTransaction.nextExecutionDate), 'MMM dd, yyyy')}
                    </p>
                  </div>
                </div>
              )}

              {/* Execution Count */}
              <div className="flex items-center space-x-2">
                <CheckCircle className="w-5 h-5 text-purple-500" />
                <div>
                  <p className="text-xs font-medium text-gray-600 uppercase tracking-wide">{t('executed')}</p>
                  <p className="font-semibold text-purple-700">
                    {recurringTransaction.executionCount} {t('times')}
                  </p>
                </div>
              </div>
            </div>
          </div>

          {/* Requires Approval Warning - Much more prominent */}
          {recurringTransaction.requiresApproval && (
            <div className="bg-orange-50 border-l-4 border-orange-400 p-4 rounded">
              <div className="flex items-center">
                <AlertCircle className="w-5 h-5 text-orange-400 mr-3" />
                <div>
                  <p className="text-orange-800 font-semibold">{t('requiresApproval')}</p>
                  <p className="text-orange-700 text-sm">{t('transactionsWillNeedApproval')}</p>
                </div>
              </div>
            </div>
          )}

          {/* Actions */}
          {showActions && (
            <div className="flex justify-end space-x-3 pt-2">
              {(recurringTransaction.status === RecurringTransactionStatus.Active ||
                recurringTransaction.status === RecurringTransactionStatus.Paused) && (
                <Button
                  variant="outline"
                  size="default"
                  onClick={handlePauseResume}
                  className="flex items-center space-x-2 px-4 py-2"
                >
                  {recurringTransaction.status === RecurringTransactionStatus.Active ? (
                    <>
                      <Pause className="w-4 h-4" />
                      <span>{t('pause')}</span>
                    </>
                  ) : (
                    <>
                      <Play className="w-4 h-4" />
                      <span>{t('resume')}</span>
                    </>
                  )}
                </Button>
              )}
            </div>
          )}

          {/* Notes */}
          {recurringTransaction.notes && (
            <div className="bg-gray-50 rounded-lg p-4 mt-4">
              <p className="text-gray-700 text-sm leading-relaxed">
                {recurringTransaction.notes}
              </p>
            </div>
          )}
        </div>
      </CardContent>
    </Card>
  );
};