import { Transaction, AccountType, TransactionType, UpdateTransactionRequest } from "../../types";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { EditTransactionBody } from "./EditTransactionModal";
import { TagList } from "@/components/ui/tag-badge";
import {
  Edit,
  Trash2,
  CalendarDays,
  FileText,
  Tag as TagIcon,
  Building2,
  Clock,
  MapPin,
  Store,
  ArrowRightLeft,
  Info,
} from "lucide-react";
import { formatDisplayDate } from "@/lib/dateUtils";
import { renderAccountIcon } from "@/lib/accountSymbolMapping";
import { useTranslation } from "react-i18next";
import type { TFunction } from "i18next";
import { formatCrossCurrencyDisplay } from "../../lib/currencyDisplay";
import { categoryDisplayName } from "@/lib/categoryName";
import { amountBackgroundClass, amountSign, amountTextClass, isOutflowType, isTransferType } from "@/lib/transactionTone";

interface TransactionDetailProps {
  transaction: Transaction | undefined;
  isOpen: boolean;
  onClose: () => void;
  onEdit: () => void;
  /** Deletes right away with an Undo toast (see useTransactionModals). */
  onDelete: () => void;
  /** Show the edit form in this same sheet (instead of closing it and opening another). */
  editing?: boolean;
  onSubmitEdit?: (transactionId: number, data: UpdateTransactionRequest) => Promise<void>;
  /** Leave the edit form: back to the details, or close when the editor was opened directly. */
  onCancelEdit?: () => void;
  /** Whether the editor was reached from the details (shows a back arrow). */
  editFromDetails?: boolean;
  isSubmitting?: boolean;
}

/** The type that decides colour and sign; old records stored some expenses as negative income. */
const effectiveType = (transaction: Transaction): TransactionType =>
  !isTransferType(transaction.type) && transaction.amount < 0 ? TransactionType.Expense : transaction.type;

const isOutflow = (transaction: Transaction) => isOutflowType(effectiveType(transaction));


const getTransactionTypeText = (transaction: Transaction, t: TFunction) => {
  if (isTransferType(transaction.type)) return t('transfer');
  return isOutflow(transaction) ? t('expense') : t('income');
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
  editing = false,
  onSubmitEdit,
  onCancelEdit,
  editFromDetails = true,
  isSubmitting = false,
}: TransactionDetailProps) => {
  const { t } = useTranslation();

  if (!transaction) return null;

  if (editing && onSubmitEdit) {
    return (
      <Dialog open onOpenChange={(open) => !open && onClose()}>
        <DialogContent className="flex flex-col overflow-hidden border border-border bg-card p-0 sm:p-0 sm:max-w-[600px]">
          <EditTransactionBody
            transaction={transaction}
            onSubmit={onSubmitEdit}
            onDone={onClose}
            onCancel={onCancelEdit ?? onClose}
            showBack={editFromDetails}
            isSubmitting={isSubmitting}
          />
        </DialogContent>
      </Dialog>
    );
  }

  const isTransfer = isTransferType(transaction.type);
  const bgColor = amountBackgroundClass(effectiveType(transaction));

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="flex flex-col overflow-hidden border border-border bg-card p-0 sm:p-0 sm:max-w-[600px]">
        <DialogHeader className="sr-only">
          <DialogTitle>{t('transactionDetails', 'Transaction Details')}</DialogTitle>
        </DialogHeader>
        {/* Details scroll; the actions below stay put */}
        <div className="min-h-0 flex-1 overflow-y-auto">
        <div className={`w-full px-6 pb-6 pt-8 sm:p-8 ${bgColor}`}>
          <div className="flex justify-between items-start">
            <div>
              <h2 className="text-2xl font-bold mb-1 text-foreground">
                {transaction.description}
              </h2>
              <div className="flex items-center gap-2 mb-4">
                <Badge variant="outline" className="text-sm font-medium">
                  {categoryDisplayName(t, transaction.categoryName)}
                </Badge>
                <span className="text-sm text-muted-foreground">
                  {getTransactionTypeText(transaction, t)}
                </span>
              </div>
              <div className="space-y-2">
                {(() => {
                  const display = formatCrossCurrencyDisplay(
                    transaction.amount,
                    transaction.currency,
                    transaction.originalAmount,
                    transaction.originalCurrency,
                    transaction.exchangeRate,
                    { 
                      showAccountInfo: true, 
                      showExchangeRate: true,
                      translations: {
                        rate: t('rate'),
                        from: t('from'),
                        account: t('account')
                      }
                    }
                  );
                  
                  const amountPrefix = amountSign(effectiveType(transaction));
                  const amountColor = amountTextClass(effectiveType(transaction));
                  
                  return (
                    <>
                      <div className={`text-2xl font-bold ${amountColor}`}>
                        {amountPrefix}{display.primary}
                      </div>
                      {display.secondary && (
                        <div className="text-sm text-muted-foreground">
                          {display.secondary}
                        </div>
                      )}
                      {display.rate && (
                        <div className="text-xs text-muted-foreground">
                          {display.rate}
                        </div>
                      )}
                    </>
                  );
                })()}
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
              label={t('lastModified')}
              value={formatDisplayDate(transaction.updatedAt)}
            />

            {transaction.merchantName && (
              <InfoField
                icon={<Store className="h-4 w-4 mr-2" />}
                label={t('merchant')}
                value={transaction.merchantName}
              />
            )}

            {transaction.location && (
              <InfoField
                icon={<MapPin className="h-4 w-4 mr-2" />}
                label={t('location')}
                value={transaction.location}
              />
            )}

            {(transaction.transferPairId || (transaction.originalCurrency && transaction.originalCurrency !== transaction.currency)) && (
              <InfoField
                icon={<ArrowRightLeft className="h-4 w-4 mr-2" />}
                label={transaction.transferPairId ? t('transfer') : t('crossCurrencyTransaction')}
                value={
                  <div className="space-y-2">
                    {transaction.transferPairId && (
                      <Badge variant="secondary" className="text-xs">
                        {t('transferTransaction')}
                      </Badge>
                    )}
                    {transaction.originalCurrency && transaction.originalCurrency !== transaction.currency && (
                      <div className="text-sm space-y-1">
                        <div>
                          <span className="text-muted-foreground">{t('transactionCurrency')}: </span>
                          <span className="font-medium">{transaction.currency}</span>
                        </div>
                        <div>
                          <span className="text-muted-foreground">{t('accountCurrency')}: </span>
                          <span className="font-medium">{transaction.originalCurrency}</span>
                        </div>
                        {transaction.exchangeRate && transaction.exchangeRate !== 1 && (
                          <div>
                            <span className="text-muted-foreground">{t('exchangeRate')}: </span>
                            <span className="font-medium">
                              1 {transaction.originalCurrency} = {transaction.exchangeRate.toFixed(4)} {transaction.currency}
                            </span>
                          </div>
                        )}
                      </div>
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
                  {t('tags')}
                </div>
                <TagList 
                  tags={transaction.tags} 
                  maxVisible={10}
                  size="md"
                />
              </div>
            )}
          </div>

        </div>
        </div>

        {/* Actions pinned to the bottom of the sheet, reachable without scrolling */}
        <DialogFooter className="static m-0 border-t border-border bg-card px-4 py-3 pb-[max(env(safe-area-inset-bottom),0.75rem)] sm:justify-end sm:border-t sm:bg-card sm:px-6 sm:py-4">
          {isTransfer ? (
            <p className="flex items-center gap-2 text-sm text-muted-foreground">
              <Info className="h-4 w-4 shrink-0" aria-hidden />
              <span>{t('transferTransaction')} - {t('cannotModify')}</span>
            </p>
          ) : (
            <>
              <Button variant="outline" onClick={onEdit}>
                <Edit className="mr-1 h-4 w-4" aria-hidden />
                {t('edit')}
              </Button>
              <Button variant="destructive" onClick={onDelete}>
                <Trash2 className="mr-1 h-4 w-4" aria-hidden />
                {t('delete')}
              </Button>
            </>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};

export default TransactionDetail;
