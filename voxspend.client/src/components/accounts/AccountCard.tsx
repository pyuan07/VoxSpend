import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Account, AccountType } from '../../types';
import { accountTypeKey } from '@/lib/money';
import { Card, Badge, Button } from '../ui';
import { formatCurrency } from '../../lib/formatters';
import { CurrencyCode } from "@/types/currency";
import { renderAccountIcon } from '../../lib/accountSymbolMapping';
import { 
  DropdownMenu, 
  DropdownMenuContent, 
  DropdownMenuItem, 
  DropdownMenuTrigger,
  DropdownMenuSeparator 
} from '../ui/dropdown-menu';
import { 
  MoreVertical, 
  Edit, 
  Star, 
  Eye, 
  Trash2,
  ArrowRight 
} from 'lucide-react';

interface AccountCardProps {
  account: Account;
  onEdit?: (account: Account) => void;
  onSetDefault?: (account: Account) => void;
  onViewDetails?: (account: Account) => void;
  onDelete?: (account: Account) => void;
  onTransfer?: (account: Account) => void;
  showActions?: boolean;
}

export const AccountCard: React.FC<AccountCardProps> = ({
  account,
  onEdit,
  onSetDefault,
  onViewDetails,
  onDelete,
  onTransfer,
  showActions = true
}) => {
  const { t } = useTranslation();
  const [isDropdownOpen, setIsDropdownOpen] = useState(false);
  
  const getAccountTypeIcon = (type: AccountType) => {
    return renderAccountIcon(type, "w-5 h-5 text-white");
  };

  // Spending lowers every balance, so a negative balance is money owed (a card or loan in debt, an overdraft).
  const getBalanceColor = (balance: number) => (balance < 0 ? 'text-destructive' : 'text-foreground');

  // Helper functions to handle delayed actions after dropdown closes
  const handleEditClick = () => {
    setIsDropdownOpen(false);
    // Small delay to allow dropdown to fully close before opening modal
    setTimeout(() => {
      onEdit?.(account);
    }, 100);
  };

  const handleDeleteClick = () => {
    setIsDropdownOpen(false);
    setTimeout(() => {
      onDelete?.(account);
    }, 100);
  };

  const handleViewDetailsClick = () => {
    setIsDropdownOpen(false);
    setTimeout(() => {
      onViewDetails?.(account);
    }, 100);
  };

  const handleSetDefaultClick = () => {
    setIsDropdownOpen(false);
    setTimeout(() => {
      onSetDefault?.(account);
    }, 100);
  };

  const handleTransferClick = () => {
    setIsDropdownOpen(false);
    setTimeout(() => {
      onTransfer?.(account);
    }, 100);
  };

  // One compact row (icon, name and type, balance, menu), so a phone shows several accounts without scrolling
  return (
    <Card className="relative transition-shadow hover:shadow-md">
      <div className="flex items-center gap-3 p-4">
        <div
          className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full text-white"
          style={{ backgroundColor: account.color }}
          aria-hidden
        >
          {getAccountTypeIcon(account.type)}
        </div>
        <div className="min-w-0 flex-1">
          <div className="flex items-start gap-2">
            <h3 className="min-w-0 font-semibold leading-snug text-foreground">
              {onViewDetails ? (
                // Stretched over the whole card, so a tap anywhere but the menu opens the account's transactions
                <button
                  type="button"
                  onClick={() => onViewDetails(account)}
                  aria-label={t('ux.viewTransactionsOf', { name: account.name })}
                  className="block min-h-0 w-full text-left after:absolute after:inset-0 after:rounded-xl focus:outline-none focus-visible:after:ring-2 focus-visible:after:ring-ring"
                >
                  <span className="line-clamp-2 break-words">{account.name}</span>
                </button>
              ) : (
                <span className="line-clamp-2 break-words">{account.name}</span>
              )}
            </h3>
            {account.isDefault && (
              <Badge className="mt-0.5 shrink-0 bg-primary/10 px-1.5 py-0 text-xs font-medium text-primary hover:bg-primary/10">
                {t('isDefault', 'Default')}
              </Badge>
            )}
          </div>
          {/* The balance sits on the second line so it never squeezes the name */}
          <div className="flex min-w-0 items-center gap-2">
            <p className="truncate text-sm text-muted-foreground">
              {t(`accountTypes.${accountTypeKey(account.type)}`)}
              {account.description && <> · {account.description}</>}
            </p>
            <p className={`ml-auto shrink-0 text-base font-semibold tabular-nums ${getBalanceColor(account.balance)}`}>
              <span className="sr-only">{t('accountBalance', 'Balance')}: </span>
              {formatCurrency(account.balance, account.currency as CurrencyCode)}
            </p>
          </div>
        </div>
        {showActions && (
          <DropdownMenu open={isDropdownOpen} onOpenChange={setIsDropdownOpen}>
            <DropdownMenuTrigger asChild>
              <Button
                variant="ghost"
                size="sm"
                className="relative z-[1] h-8 w-8 p-0"
                aria-label={t('accountActions', { name: account.name })}
              >
                <MoreVertical className="h-4 w-4" aria-hidden />
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="end">
              {onViewDetails && (
                <DropdownMenuItem onClick={handleViewDetailsClick}>
                  <Eye className="mr-2 h-4 w-4" />
                  {t('ux.viewTransactions')}
                </DropdownMenuItem>
              )}
              {onEdit && (
                <DropdownMenuItem onClick={handleEditClick}>
                  <Edit className="mr-2 h-4 w-4" />
                  {t('edit', 'Edit')}
                </DropdownMenuItem>
              )}
              {onSetDefault && !account.isDefault && (
                <DropdownMenuItem onClick={handleSetDefaultClick}>
                  <Star className="mr-2 h-4 w-4" />
                  {t('setAsDefault', 'Set Default')}
                </DropdownMenuItem>
              )}
              {onTransfer && (
                <DropdownMenuItem onClick={handleTransferClick}>
                  <ArrowRight className="mr-2 h-4 w-4" />
                  {t('transferFunds', 'Transfer Funds')}
                </DropdownMenuItem>
              )}
              {onDelete && (
                <>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem 
                    onClick={handleDeleteClick}
                    className="text-destructive focus:text-destructive"
                  >
                    <Trash2 className="mr-2 h-4 w-4" />
                    {t('delete', 'Delete')}
                  </DropdownMenuItem>
                </>
              )}
            </DropdownMenuContent>
          </DropdownMenu>
        )}
      </div>
    </Card>
  );
};
