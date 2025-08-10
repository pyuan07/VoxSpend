import { Transaction } from "../../types";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent } from "@/components/ui/dialog";
import { TagList } from "@/components/ui/tag-badge";
import {
  Edit,
  Trash2,
  CalendarDays,
  FileText,
  Tag as TagIcon,
} from "lucide-react";
import { formatDisplayDate } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";
import { useTranslation } from "react-i18next";

interface TransactionDetailProps {
  transaction: Transaction | undefined;
  isOpen: boolean;
  onClose: () => void;
  onEdit: () => void;
  onDelete: () => void;
}

// Utility function for formatting amount with color
const formatCurrencyWithColor = (amount: number, type?: number) => {
  const isExpense = type === 0 || amount < 0;
  const formattedAmount = formatCurrency(amount);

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
  value: string | null | undefined;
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
          <p className="text-base text-foreground whitespace-pre-wrap">{value}</p>
        </div>
      ) : (
        <p className="text-base text-foreground">{value}</p>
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
  const bgColor = isExpense ? "bg-red-50 dark:bg-red-950/20" : "bg-green-50 dark:bg-green-950/20";

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[650px] p-0 overflow-hidden bg-card border border-border">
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
              {transaction.tags && transaction.tags.length > 0 && (
                <div className="mb-4">
                  <TagList 
                    tags={transaction.tags} 
                    maxVisible={5}
                    size="md"
                  />
                </div>
              )}
              <div>
                {formatCurrencyWithColor(transaction.amount, transaction.type)}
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
                  Tags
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
            <Button variant="outline" size="sm" onClick={onEdit}>
              <Edit className="h-4 w-4 mr-1" />
              {t('edit')}
            </Button>
            <Button variant="destructive" size="sm" onClick={onDelete}>
              <Trash2 className="h-4 w-4 mr-1" />
              {t('delete')}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
};

export default TransactionDetail;
