/**
 * Reusable Transaction Item Component
 * Displays a single transaction in a consistent format across different views
 */

import React from 'react';
import { format } from 'date-fns';
import { Transaction, TransactionType } from '../../types';
import { getCategoryIconElement } from '../../lib/categoryUtils';
import { renderCategoryIcon } from '../../lib/categorySymbolMapping';
import { useCurrency } from '../../hooks/useCurrency';
import { Card, CardContent } from '../ui/card';
import { TagList } from '../ui/tag-badge';

interface TransactionItemProps {
  transaction: Transaction;
  onClick?: (transaction: Transaction) => void;
  showDate?: boolean;
  showTime?: boolean;
  showCategory?: boolean;
  showNotes?: boolean;
  showTags?: boolean;
  className?: string;
  variant?: 'default' | 'compact' | 'detailed';
  onTagClick?: (tag: any) => void;
}

export const TransactionItem: React.FC<TransactionItemProps> = ({
  transaction,
  onClick,
  showDate = false,
  showTime = false,
  showCategory = true,
  showNotes = true,
  showTags = true,
  className = '',
  variant = 'default',
  onTagClick
}) => {
  const { formatCurrency } = useCurrency();

  const handleClick = () => {
    if (onClick) {
      onClick(transaction);
    }
  };

  const isExpense = transaction.type === TransactionType.Expense;
  const amountColor = isExpense ? 'text-red-600' : 'text-green-600';
  const amountPrefix = isExpense ? '-' : '+';

  // Format transaction date/time
  const formatDateTime = () => {
    const date = new Date(transaction.transactionDate);
    if (showDate && showTime) {
      return format(date, 'MMM d, yyyy • h:mm a');
    } else if (showDate) {
      return format(date, 'MMM d, yyyy');
    } else if (showTime) {
      return format(date, 'h:mm a');
    }
    return '';
  };

  const dateTimeString = formatDateTime();

  // Category icon helper using Lucide React icons with circular background
  const getCategoryDisplay = (size = "h-4 w-4") => {
    return (
      <div 
        className="w-8 h-8 rounded-full flex items-center justify-center text-white"
        style={{ backgroundColor: transaction.categoryColor || '#e5e7eb' }}
      >
        {renderCategoryIcon(transaction.categoryName, transaction.type, `${size} text-white`)}
      </div>
    );
  };

  if (variant === 'compact') {
    return (
      <div
        onClick={handleClick}
        className={`flex items-center justify-between p-2 hover:bg-gray-50 cursor-pointer transition-colors ${className}`}
      >
        <div className="flex items-center space-x-2 flex-1">
          {getCategoryDisplay("h-4 w-4")}
          <div className="flex-1 min-w-0">
            <div className="text-sm font-medium text-gray-900 truncate">
              {transaction.description}
            </div>
            <div className="flex items-center gap-2 flex-wrap">
              {showCategory && (
                <span className="text-xs text-gray-500 truncate">
                  {transaction.categoryName}
                </span>
              )}
              {showTags && transaction.tags && transaction.tags.length > 0 && (
                <TagList 
                  tags={transaction.tags} 
                  maxVisible={2} 
                  size="sm" 
                  showIcon={false}
                  onTagClick={onTagClick}
                />
              )}
            </div>
          </div>
        </div>
        <div className={`text-sm font-medium ${amountColor}`}>
          {amountPrefix}{formatCurrency(transaction.amount, transaction.currency)}
        </div>
      </div>
    );
  }

  if (variant === 'detailed') {
    return (
      <Card
        onClick={handleClick}
        className={`cursor-pointer hover:shadow-md transition-all ${className}`}
      >
        <CardContent className="p-4">
          <div className="flex items-start justify-between">
            <div className="flex items-start space-x-3 flex-1">
              {getCategoryDisplay()}
              <div className="flex-1 min-w-0">
                <div className="font-medium text-gray-900 truncate">
                  {transaction.description}
                </div>
                {showCategory && (
                  <div className="text-sm text-gray-500 truncate">
                    {transaction.categoryName}
                  </div>
                )}
                {dateTimeString && (
                  <div className="text-xs text-gray-400 mt-1">
                    {dateTimeString}
                  </div>
                )}
                {showNotes && transaction.notes && (
                  <div className="text-xs text-gray-400 mt-1 line-clamp-2">
                    {transaction.notes}
                  </div>
                )}
                {showTags && transaction.tags && transaction.tags.length > 0 && (
                  <div className="mt-2">
                    <TagList 
                      tags={transaction.tags} 
                      maxVisible={3} 
                      size="sm" 
                      onTagClick={onTagClick}
                    />
                  </div>
                )}
                {transaction.isVoiceGenerated && (
                  <div className="text-xs text-blue-600 mt-1">
                    Voice Generated
                  </div>
                )}
              </div>
            </div>
            <div className={`font-medium text-right ml-3 ${amountColor}`}>
              <div>{amountPrefix}{formatCurrency(transaction.amount, transaction.currency)}</div>
              <div className="text-xs text-gray-500 mt-1">
                {transaction.currency}
              </div>
            </div>
          </div>
        </CardContent>
      </Card>
    );
  }

  // Default variant
  return (
    <Card
      onClick={handleClick}
      className={`cursor-pointer hover:bg-gray-50 transition-colors ${className}`}
    >
      <CardContent className="p-4">
        <div className="flex items-center gap-4">
          {getCategoryDisplay()}

          <div className="flex-1">
            <div className="font-medium">{transaction.description}</div>
            <div className="text-sm text-gray-500 flex items-center gap-2">
              {showCategory && <span>{transaction.categoryName}</span>}
              {dateTimeString && (
                <>
                  {showCategory && <span>•</span>}
                  <span>{dateTimeString}</span>
                </>
              )}
            </div>
            {showNotes && transaction.notes && (
              <div className="text-xs text-gray-400 mt-1">{transaction.notes}</div>
            )}
            {showTags && transaction.tags && transaction.tags.length > 0 && (
              <div className="mt-2">
                <TagList 
                  tags={transaction.tags} 
                  maxVisible={3} 
                  size="sm" 
                  onTagClick={onTagClick}
                />
              </div>
            )}
            {transaction.isVoiceGenerated && (
              <div className="text-xs text-blue-600 mt-1">Voice Generated</div>
            )}
          </div>

          <div className="font-medium text-right">
            <span className={amountColor}>
              {amountPrefix}
              <span className="whitespace-nowrap">
                {formatCurrency(transaction.amount, transaction.currency)}
              </span>
            </span>
            <div className="text-xs text-gray-500">{transaction.currency}</div>
          </div>
        </div>
      </CardContent>
    </Card>
  );
};