import { Transaction, AccountType, TransactionType } from "../../types";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { TagList } from "@/components/ui/tag-badge";
import {
  Edit,
  Trash2,
  CalendarDays,
  FileText,
  Tag as TagIcon,
  Building2,
  CreditCard,
  Clock,
  MapPin,
  Store,
  ArrowRightLeft,
  Info,
} from "lucide-react";
import { formatDisplayDate } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";
import { getCurrencySymbol, getCurrencyName } from "../../types/currency";
import { renderAccountIcon } from "@/lib/accountSymbolMapping";
import accountService from "@/services/api/accountService";
import { useTranslation } from "react-i18next";

interface TransactionDetailProps {
  transaction: Transaction | undefined;
  isOpen: boolean;
  onClose: () => void;
  onEdit: () => void;
  onDelete: () => void;
}

// Utility function for formatting amount with color and currency
const formatCurrencyWithColor = (amount: number, currency: string, type?: number) => {
  const isExpense = type === 0 || amount < 0;
  const formattedAmount = formatCurrency(amount, currency as any);

  return isExpense ? (
    <span className="text-red-600 dark:text-red-400 text-2xl font-bold">-{formattedAmount}</span>
  ) : (
    <span className="text-green-600 dark:text-green-400 text-2xl font-bold">{formattedAmount}</span>
  );
};

const getTransactionTypeText = (transaction: Transaction, t: any) => {
  return transaction.type === 0 || transaction.amount < 0
    ? t('expense')
    : t('income');
};

// Information field component for consistent styling
interface InfoFieldProps {
  icon: React.ReactNode;
  label: string;
  value: string | React.ReactNode | null | undefined;
  fullWidth?: boolean;
}

const InfoField = ({
  icon,
  label,
  value,
  fullWidth = false,
}: InfoFieldProps) => {
  if (!value) return null;

  return (
    <div className={`space-y-1 ${fullWidth ? "col-span-2" : ""}`}>
      <div className="flex items-center text-muted-foreground text-sm mb-1">
        {icon}
        {label}
      </div>
      {label.toLowerCase().includes('note') ? (
        <div className="bg-muted/30 p-4 rounded-md">
          <p className="text-base text-foreground whitespace-pre-wrap">{typeof value === 'string' ? value : value}</p>
        </div>
      ) : (
        <div className="text-base text-foreground">{typeof value === 'string' ? value : value}</div>
      )}
    </div>
  );
};

const TransactionDetail = ({
  transaction,
  isOpen,
  onClose,
  onEdit,
  onDelete,
}: TransactionDetailProps) => {
  const { t } = useTranslation();
  
  if (!transaction) return null;

  const isExpense = transaction.type === 0 || transaction.amount < 0;
  const isTransfer = transaction.type === TransactionType.TransferOut || transaction.type === TransactionType.TransferIn; // TransferOut or TransferIn
  const bgColor = isExpense ? "bg-red-50 dark:bg-red-950/20" : "bg-green-50 dark:bg-green-950/20";

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[650px] p-0 overflow-hidden bg-card border border-border">
        <DialogHeader className="sr-only">
          <DialogTitle>{t('transactionDetails', 'Transaction Details')}</DialogTitle>
        </DialogHeader>
        <div className={`w-full p-8 ${bgColor}`}>
          <div className="flex justify-between items-start">
            <div>
              <h2 className="text-2xl font-bold mb-1 text-foreground">
                {transaction.description}
              </h2>
              <div className="flex items-center gap-2 mb-4">
                <Badge variant="outline" className="text-sm font-medium">
                  {transaction.categoryName}
                </Badge>
                <span className="text-sm text-muted-foreground">
                  {getTransactionTypeText(transaction, t)}
                </span>
              </div>
              <div className="flex items-center gap-2">
                {formatCurrencyWithColor(transaction.amount, transaction.currency, transaction.type)}
                <Badge variant="outline" className="text-xs text-muted-foreground">
                  {getCurrencyName(transaction.currency as any)}
                </Badge>
              </div>
            </div>
          </div>
        </div>

        <div className="p-6 space-y-6 bg-card">
          <div className="grid grid-cols-2 gap-6">
            <InfoField
              icon={<CalendarDays className="h-4 w-4 mr-2" />}
              label={t('date')}
              value={formatDisplayDate(transaction.transactionDate)}
            />

            {transaction.accountName && (
              <InfoField
                icon={<Building2 className="h-4 w-4 mr-2" />}
                label={t('account')}
                value={
                  <div className="flex items-center gap-2">
                    <div 
                      className="w-4 h-4 rounded-full flex items-center justify-center text-xs"
                      style={{ backgroundColor: '#6366f1' }}
                    >
                      {renderAccountIcon(AccountType.Checking, "w-3 h-3 text-white")}
                    </div>
                    <span>{transaction.accountName}</span>
                  </div>
                }
              />
            )}

            <InfoField
              icon={<Clock className="h-4 w-4 mr-2" />}
              label={t('created')}
              value={formatDisplayDate(transaction.createdAt)}
            />

            <InfoField
              icon={<Clock className="h-4 w-4 mr-2" />}
              label={t('lastModified', 'Last Modified')}
              value={formatDisplayDate(transaction.updatedAt)}
            />

            {transaction.merchantName && (
              <InfoField
                icon={<Store className="h-4 w-4 mr-2" />}
                label={t('merchant', 'Merchant')}
                value={transaction.merchantName}
              />
            )}

            {transaction.location && (
              <InfoField
                icon={<MapPin className="h-4 w-4 mr-2" />}
                label={t('location', 'Location')}
                value={transaction.location}
              />
            )}

            {transaction.transferPairId && (
              <InfoField
                icon={<ArrowRightLeft className="h-4 w-4 mr-2" />}
                label={t('transfer')}
                value={
                  <div className="flex items-center gap-2">
                    <Badge variant="secondary" className="text-xs">
                      {t('transferTransaction', 'Transfer Transaction')}
                    </Badge>
                    {transaction.exchangeRate && transaction.exchangeRate !== 1 && (
                      <span className="text-xs text-muted-foreground">
                        {t('exchangeRate')}: {transaction.exchangeRate.toFixed(6)}
                      </span>
                    )}
                  </div>
                }
                fullWidth
              />
            )}

            <InfoField
              icon={<FileText className="h-4 w-4 mr-2" />}
              label={t('notes')}
              value={transaction.notes}
              fullWidth
            />

            {transaction.tags && transaction.tags.length > 0 && (
              <div className="col-span-2 space-y-1">
                <div className="flex items-center text-muted-foreground text-sm mb-1">
                  <TagIcon className="h-4 w-4 mr-2" />
                  {t('tags', 'Tags')}
                </div>
                <TagList 
                  tags={transaction.tags} 
                  maxVisible={10}
                  size="md"
                />
              </div>
            )}
          </div>

          <div className="flex justify-end gap-2 pt-4 border-t border-border mt-6">
            {isTransfer ? (
              <div className="flex items-center gap-2 text-muted-foreground text-sm">
                <Info className="h-4 w-4" />
                <span>{t('transferTransaction')} - {t('cannotModify', 'Cannot be modified')}</span>
              </div>
            ) : (
              <>
                <Button variant="outline" size="sm" onClick={onEdit}>
                  <Edit className="h-4 w-4 mr-1" />
                  {t('edit')}
                </Button>
                <Button variant="destructive" size="sm" onClick={onDelete}>
                  <Trash2 className="h-4 w-4 mr-1" />
                  {t('delete')}
                </Button>
              </>
            )}
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
};

export default TransactionDetail;
