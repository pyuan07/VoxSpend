/**
 * Reusable Transaction Item Component
 * Displays a single transaction in a consistent format across different views
 */

import React from 'react';
import { useDateFormat } from '@/lib/dateLocale';
import { Tag, Transaction, TransactionType } from '../../types';
import { renderIcon } from '../../lib/iconRenderer';
import { Card, CardContent } from '../ui/card';
import { TagList } from '../ui/tag-badge';
import { formatCrossCurrencyDisplay } from '../../lib/currencyDisplay';
import { useTranslation } from 'react-i18next';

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
  onTagClick?: (tag: Tag) => void;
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
  const { t } = useTranslation();
  const { formatDate } = useDateFormat();
  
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

  const handleClick = () => {
    if (onClick) {
      onClick(transaction);
    }
  };

  const isExpense = transaction.type === TransactionType.Expense;
  const amountColor = isExpense ? 'text-expense' : 'text-income';
  const amountPrefix = isExpense ? '-' : '+';

  // Format transaction date/time
  const formatDateTime = () => {
    const date = new Date(transaction.transactionDate);
    if (showDate && showTime) {
      return formatDate(date, { dateStyle: 'medium', timeStyle: 'short' });
    } else if (showDate) {
      return formatDate(date, { dateStyle: 'medium' });
    } else if (showTime) {
      return formatDate(date, { timeStyle: 'short' });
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
        {renderIcon(transaction.categoryIcon, transaction.type, `${size} text-white`)}
      </div>
    );
  };

  if (variant === 'compact') {
    return (
      <div
        onClick={handleClick}
        onKeyDown={(e) => {
          if (e.key === 'Enter' || e.key === ' ') {
            e.preventDefault();
            handleClick();
          }
        }}
        role={onClick ? 'button' : undefined}
        tabIndex={onClick ? 0 : undefined}
        className={`flex items-center justify-between p-2 hover:bg-muted cursor-pointer transition-colors ${className}`}
      >
        <div className="flex items-center space-x-2 flex-1">
          {getCategoryDisplay("h-4 w-4")}
          <div className="flex-1 min-w-0">
            <div className="text-sm font-medium text-foreground truncate">
              {transaction.description}
            </div>
            <div className="flex items-center gap-2 flex-wrap">
              {showCategory && (
                <span className="text-xs text-muted-foreground truncate">
                  {getCategoryDisplayName(transaction.categoryName)}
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
          {(() => {
            const display = formatCrossCurrencyDisplay(
              transaction.amount,
              transaction.currency,
              transaction.originalAmount,
              transaction.originalCurrency,
              transaction.exchangeRate,
              { compact: true, showAccountInfo: false }
            );
            
            return (
              <div className="text-right">
                <div>{amountPrefix}{display.primary}</div>
                {display.secondary && (
                  <div className="text-xs text-muted-foreground mt-0.5">
                    {display.secondary}
                  </div>
                )}
              </div>
            );
          })()
        }</div>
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
                <div className="font-medium text-foreground truncate">
                  {transaction.description}
                </div>
                {showCategory && (
                  <div className="text-sm text-muted-foreground truncate">
                    {getCategoryDisplayName(transaction.categoryName)}
                  </div>
                )}
                {dateTimeString && (
                  <div className="text-xs text-muted-foreground mt-1">
                    {dateTimeString}
                  </div>
                )}
                {showNotes && transaction.notes && (
                  <div className="text-xs text-muted-foreground mt-1 line-clamp-2">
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
                  <div className="text-xs text-primary mt-1">
                    {t("ui.transaction.voiceGenerated")}
                  </div>
                )}
              </div>
            </div>
            <div className={`font-medium text-right ml-3 ${amountColor}`}>
              {(() => {
                const display = formatCrossCurrencyDisplay(
                  transaction.amount,
                  transaction.currency,
                  transaction.originalAmount,
                  transaction.originalCurrency,
                  transaction.exchangeRate,
                  { compact: false, showAccountInfo: true, showExchangeRate: true }
                );
                
                return (
                  <div>
                    <div>{amountPrefix}{display.primary}</div>
                    {display.secondary && (
                      <div className="text-xs text-muted-foreground mt-1">
                        {display.secondary}
                      </div>
                    )}
                    {display.rate && (
                      <div className="text-xs text-muted-foreground mt-0.5">
                        {display.rate}
                      </div>
                    )}
                  </div>
                );
              })()
            }</div>
          </div>
        </CardContent>
      </Card>
    );
  }

  // Default variant
  return (
    <Card
      onClick={handleClick}
      className={`cursor-pointer hover:bg-muted transition-colors ${className}`}
    >
      <CardContent className="p-4">
        <div className="flex items-center gap-4">
          {getCategoryDisplay()}

          <div className="flex-1">
            <div className="font-medium">{transaction.description}</div>
            <div className="text-sm text-muted-foreground flex items-center gap-2">
              {showCategory && <span>{getCategoryDisplayName(transaction.categoryName)}</span>}
              {dateTimeString && (
                <>
                  {showCategory && <span>•</span>}
                  <span>{dateTimeString}</span>
                </>
              )}
            </div>
            {showNotes && transaction.notes && (
              <div className="text-xs text-muted-foreground mt-1">{transaction.notes}</div>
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
              <div className="text-xs text-primary mt-1">{t("ui.transaction.voiceGenerated")}</div>
            )}
          </div>

          <div className="font-medium text-right">
            {(() => {
              const display = formatCrossCurrencyDisplay(
                transaction.amount,
                transaction.currency,
                transaction.originalAmount,
                transaction.originalCurrency,
                transaction.exchangeRate,
                { compact: false, showAccountInfo: false }
              );
              
              return (
                <div>
                  <span className={amountColor}>
                    {amountPrefix}
                    <span className="whitespace-nowrap">
                      {display.primary}
                    </span>
                  </span>
                  {display.secondary && (
                    <div className="text-xs text-muted-foreground mt-1">
                      {display.secondary}
                    </div>
                  )}
                </div>
              );
            })()
          }</div>
        </div>
      </CardContent>
    </Card>
  );
};