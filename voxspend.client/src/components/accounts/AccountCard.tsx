import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Account, AccountType } from '../../types';
import { Card, CardContent, CardHeader, CardTitle, Badge, Button } from '../ui';
import { formatCurrency } from '../../lib/formatters';
import { CurrencyCode } from "@/types/currency";
import accountService from '../../services/api/accountService';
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

  return (
    <Card className="relative transition-all hover:shadow-lg">
      {account.isDefault && (
        <Badge className="absolute -top-2 -right-2 bg-primary text-primary-foreground">
          {t('isDefault', 'Default')}
        </Badge>
      )}
      
      <CardHeader className="pb-3">
        <div className="flex items-start justify-between">
          <div className="flex items-center gap-3">
            <div 
              className="w-10 h-10 rounded-full flex items-center justify-center text-white text-lg font-semibold"
              style={{ backgroundColor: account.color }}
            >
              {getAccountTypeIcon(account.type)}
            </div>
            <div>
              <CardTitle className="text-lg font-semibold">{account.name}</CardTitle>
              <p className="text-sm text-muted-foreground">
                {accountService.getAccountTypeDisplayName(account.type)}
              </p>
            </div>
          </div>
          
          {showActions && (
            <DropdownMenu open={isDropdownOpen} onOpenChange={setIsDropdownOpen}>
              <DropdownMenuTrigger asChild>
                <Button
                  variant="ghost"
                  size="sm"
                  className="h-8 w-8 p-0"
                  aria-label={t('accountActions', { name: account.name })}
                >
                  <MoreVertical className="h-4 w-4" aria-hidden />
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end">
                {onViewDetails && (
                  <DropdownMenuItem onClick={handleViewDetailsClick}>
                    <Eye className="mr-2 h-4 w-4" />
                    {t('viewDetails', 'View Details')}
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
      </CardHeader>

      <CardContent className="pt-0">
        <div className="space-y-3">
          <div className="flex justify-between items-center">
            <span className="text-sm text-muted-foreground">{t('accountBalance', 'Balance')}</span>
            <span className={`text-lg font-bold ${getBalanceColor(account.balance)}`}>
              {formatCurrency(account.balance, account.currency as CurrencyCode)}
            </span>
          </div>

          {account.description && (
            <p className="text-sm text-muted-foreground line-clamp-2">
              {account.description}
            </p>
          )}
        </div>
      </CardContent>
    </Card>
  );
};