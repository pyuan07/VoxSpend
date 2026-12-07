import React, { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Account } from '../../types';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '../ui';
import { useAccountStore } from '../../stores/accountStore';
import accountService from '../../services/api/accountService';
import { formatCurrency } from '../../lib/formatters';
import { CurrencyCode } from "@/types/currency";
import { renderAccountIcon } from '../../lib/accountSymbolMapping';

interface AccountSelectProps {
  /** Id of the trigger, for a <Label htmlFor>. */
  id?: string;
  value?: number | string;
  onValueChange: (value: string) => void;
  placeholder?: string;
  disabled?: boolean;
  showBalance?: boolean;
  className?: string;
}

export const AccountSelect: React.FC<AccountSelectProps> = ({
  id,
  value,
  onValueChange,
  placeholder = "Select account",
  disabled = false,
  showBalance = true,
  className
}) => {
  const { t } = useTranslation();
  const { accounts, fetchAccounts, isLoading } = useAccountStore();

  useEffect(() => {
    if (accounts.length === 0 && !isLoading) {
      fetchAccounts();
    }
  }, [accounts.length, isLoading, fetchAccounts]);

  const getAccountTypeIcon = (account: Account) => {
    return renderAccountIcon(account.type, "w-3 h-3");
  };

  const activeAccounts = accounts.filter(account => account.isActive);
  const selectedAccount = activeAccounts.find(account => account.id.toString() === value?.toString());

  return (
    <Select 
      value={value?.toString() || undefined} 
      onValueChange={onValueChange}
      disabled={disabled || isLoading}
    >
      <SelectTrigger id={id} className={className}>
        <SelectValue placeholder={isLoading ? t('loadingAccounts', 'Loading accounts...') : placeholder}>
          {selectedAccount && (
            <div className="flex items-center gap-2">
              <div 
                className="w-4 h-4 rounded-full flex items-center justify-center text-xs"
                style={{ backgroundColor: selectedAccount.color }}
              >
                {getAccountTypeIcon(selectedAccount)}
              </div>
              <span className="truncate">{selectedAccount.name}</span>
              {showBalance && (
                <span className="text-muted-foreground text-sm ml-auto">
                  {formatCurrency(selectedAccount.balance, selectedAccount.currency as CurrencyCode)}
                </span>
              )}
            </div>
          )}
        </SelectValue>
      </SelectTrigger>
      <SelectContent>
        {activeAccounts.length === 0 && !isLoading ? (
          <SelectItem value="no-accounts" disabled>
            {t('noAccountsAvailable', 'No accounts available')}
          </SelectItem>
        ) : (
          activeAccounts.map((account) => (
            <SelectItem key={account.id} value={account.id.toString()}>
              <div className="flex items-center justify-between w-full gap-2">
                <div className="flex items-center gap-2 flex-1 min-w-0">
                  <div 
                    className="w-4 h-4 rounded-full flex items-center justify-center text-xs flex-shrink-0"
                    style={{ backgroundColor: account.color }}
                  >
                    {getAccountTypeIcon(account)}
                  </div>
                  <div className="flex flex-col min-w-0">
                    <span className="truncate font-medium">{account.name}</span>
                    <span className="text-xs text-muted-foreground truncate">
                      {accountService.getAccountTypeDisplayName(account.type)}
                    </span>
                  </div>
                  {account.isDefault && (
                    <span className="text-xs bg-primary/15 text-primary px-1 py-0.5 rounded">
                      {t('isDefault', 'Default')}
                    </span>
                  )}
                </div>
                {showBalance && (
                  <span className="text-sm text-muted-foreground flex-shrink-0">
                    {formatCurrency(account.balance, account.currency as CurrencyCode)}
                  </span>
                )}
              </div>
            </SelectItem>
          ))
        )}
      </SelectContent>
    </Select>
  );
};