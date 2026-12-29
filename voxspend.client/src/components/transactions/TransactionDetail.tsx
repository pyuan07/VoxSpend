import { useEffect } from "react";
import { Transaction, TransactionType, UpdateTransactionRequest, CurrencyCodeType } from "../../types";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { renderIcon } from "@/lib/iconRenderer";
import { formatCurrency } from "@/lib/formatters";
import { EditTransactionBody } from "./EditTransactionModal";
import { useAccountStore } from "@/stores/accountStore";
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
  Mic,
} from "lucide-react";
import { formatDisplayDate } from "@/lib/dateUtils";
import { useTranslation } from "react-i18next";
import type { TFunction } from "i18next";
import { formatCrossCurrencyDisplay } from "../../lib/currencyDisplay";
import { categoryDisplayName } from "@/lib/categoryName";
import { amountSign, amountTextClass, isOutflowType, isTransferType } from "@/lib/transactionTone";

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

interface Fact {
  key: string;
  icon: React.ReactNode;
  label: string;
  value: React.ReactNode;
}

/** The detail rows, one per field the transaction has. */
function transactionFacts(transaction: Transaction, accountName: string | undefined, t: TFunction): Fact[] {
  return [
    { key: "date", icon: <CalendarDays className="h-4 w-4" />, label: t('date'), value: formatDisplayDate(transaction.transactionDate) },
    ...(accountName
      ? [{ key: "account", icon: <Building2 className="h-4 w-4" />, label: t('account'), value: accountName }]
      : []),
    ...(transaction.merchantName
      ? [{ key: "merchant", icon: <Store className="h-4 w-4" />, label: t('merchant'), value: transaction.merchantName }]
      : []),
    ...(transaction.location
      ? [{ key: "location", icon: <MapPin className="h-4 w-4" />, label: t('location'), value: transaction.location }]
      : []),
    ...(transaction.notes
      ? [{ key: "notes", icon: <FileText className="h-4 w-4" />, label: t('notes'), value: <span className="whitespace-pre-wrap">{transaction.notes}</span> }]
      : []),
    ...(transaction.tags && transaction.tags.length > 0
      ? [{ key: "tags", icon: <TagIcon className="h-4 w-4" />, label: t('tags'), value: <TagList tags={transaction.tags} maxVisible={10} size="sm" /> }]
      : []),
    ...(transaction.processedText || transaction.originalVoiceText
      ? [{ key: "heard", icon: <Mic className="h-4 w-4" />, label: t('ux.heard'), value: <span className="italic">“{transaction.processedText || transaction.originalVoiceText}”</span> }]
      : []),
  ];
}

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
  const accounts = useAccountStore((st) => st.accounts);
  const fetchAccounts = useAccountStore((st) => st.fetchAccounts);

  useEffect(() => {
    if (transaction && !transaction.accountName && accounts.length === 0) void fetchAccounts();
  }, [transaction, accounts.length, fetchAccounts]);

  if (!transaction) return null;

  if (editing && onSubmitEdit) {
    return (
      // `isOpen` is only the detail view's flag, and it is false while editing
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
  const type = effectiveType(transaction);
  // The list API leaves the account name out: take it from the loaded accounts
  const accountName = transaction.accountName ?? accounts.find((a) => a.id === transaction.accountId)?.name;
  const display = formatCrossCurrencyDisplay(
    transaction.amount,
    transaction.currency,
    transaction.originalAmount,
    transaction.originalCurrency,
    transaction.exchangeRate,
    { compact: true, showAccountInfo: false }
  );
  // Paid in another currency than the account: what the account was charged, and at what rate
  const converted =
    !isTransfer && !!transaction.originalCurrency && transaction.originalCurrency !== transaction.currency && !!transaction.originalAmount;
  const rateText =
    converted && transaction.exchangeRate
      ? `1 ${transaction.currency} = ${(1 / transaction.exchangeRate).toFixed(4)} ${transaction.originalCurrency}`
      : null;

  const facts = transactionFacts(transaction, accountName, t);

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="flex flex-col overflow-hidden border border-border bg-card p-0 sm:p-0 sm:max-w-[560px]">
        {/* Details scroll; the actions below stay put */}
        <div className="min-h-0 flex-1 overflow-y-auto">
          {/* What, how much, and (across currencies) what the account was charged */}
          <div className="flex items-start gap-4 border-b border-border px-5 pb-5 pt-7 sm:px-6 sm:pt-6">
            <span
              className="flex h-12 w-12 shrink-0 items-center justify-center rounded-full text-white"
              style={{ backgroundColor: transaction.categoryColor || 'hsl(var(--muted-foreground))' }}
              aria-hidden
            >
              {isTransfer ? <ArrowRightLeft className="h-5 w-5" /> : renderIcon(transaction.categoryIcon, transaction.type, "h-5 w-5 text-white")}
            </span>
            <div className="min-w-0 flex-1 pr-6">
              <DialogHeader className="space-y-0 text-left">
                <DialogTitle className="break-words text-lg font-semibold leading-snug text-foreground">
                  {transaction.description}
                </DialogTitle>
                <DialogDescription className="text-sm text-muted-foreground">
                  {isTransfer ? t('transfer') : categoryDisplayName(t, transaction.categoryName)} · {getTransactionTypeText(transaction, t)}
                </DialogDescription>
              </DialogHeader>
              <p className={`mt-3 text-3xl font-semibold tabular-nums ${amountTextClass(type)}`}>
                {amountSign(type)}
                {display.primary}
              </p>
              {converted && (
                <p className="mt-1 text-sm text-muted-foreground">
                  {t('ux.chargedTo', {
                    amount: formatCurrency(transaction.originalAmount as number, transaction.originalCurrency as CurrencyCodeType),
                    account: accountName ?? transaction.originalCurrency,
                  }).replace(/^≈\s*/, '')}
                  {rateText && <span className="block text-xs">{rateText}</span>}
                </p>
              )}
            </div>
          </div>

          {/* The facts, one per row */}
          <dl className="divide-y divide-border px-5 sm:px-6">
            {facts.map((fact) => (
              <div key={fact.key} className="flex items-start gap-3 py-3 text-sm">
                <dt className="flex w-24 shrink-0 items-center gap-2 text-muted-foreground">
                  <span aria-hidden>{fact.icon}</span>
                  {fact.label}
                </dt>
                <dd className="min-w-0 flex-1 break-words text-foreground">{fact.value}</dd>
              </div>
            ))}
          </dl>

          <p className="px-5 pb-4 pt-1 text-xs text-muted-foreground sm:px-6">
            <Clock className="mr-1 inline h-3 w-3 align-[-1px]" aria-hidden />
            {t('created')} {formatDisplayDate(transaction.createdAt)}
            {transaction.updatedAt && transaction.updatedAt !== transaction.createdAt && (
              <> · {t('lastModified')} {formatDisplayDate(transaction.updatedAt)}</>
            )}
          </p>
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
              <Button variant="outline" onClick={onDelete} className="text-destructive hover:bg-destructive/10 hover:text-destructive">
                <Trash2 className="mr-1 h-4 w-4" aria-hidden />
                {t('delete')}
              </Button>
              {/* Opening the dialog must not leave the keyboard on Delete, which acts without asking */}
              <Button onClick={onEdit} autoFocus>
                <Edit className="mr-1 h-4 w-4" aria-hidden />
                {t('edit')}
              </Button>
            </>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};

export default TransactionDetail;
