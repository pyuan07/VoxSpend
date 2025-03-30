import { Transaction } from "../../types";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent } from "@/components/ui/dialog";
import {
  Edit,
  Trash2,
  CalendarDays,
  FileText,
} from "lucide-react";
import { formatDisplayDate } from "@/lib/dateUtils";
import { formatCurrency } from "@/lib/formatters";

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
    <span className="text-red-600 text-2xl font-bold">-{formattedAmount}</span>
  ) : (
    <span className="text-green-600 text-2xl font-bold">{formattedAmount}</span>
  );
};

const getTransactionTypeText = (transaction: Transaction) => {
  return transaction.type === 0 || transaction.amount < 0
    ? "Expense"
    : "Income";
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
      <div className="flex items-center text-gray-500 text-sm mb-1">
        {icon}
        {label}
      </div>
      {label === "Notes" ? (
        <div className="bg-gray-50 p-4 rounded-md">
          <p className="text-base whitespace-pre-wrap">{value}</p>
        </div>
      ) : (
        <p className="text-base">{value}</p>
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
  if (!transaction) return null;

  const isExpense = transaction.type === 0 || transaction.amount < 0;
  const bgColor = isExpense ? "bg-red-50" : "bg-green-50";

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[650px] p-0 overflow-hidden">
        <div className={`w-full p-8 ${bgColor}`}>
          <div className="flex justify-between items-start">
            <div>
              <h2 className="text-2xl font-bold mb-1">
                {transaction.description}
              </h2>
              <div className="flex items-center gap-2 mb-4">
                <Badge variant="outline" className="text-sm font-medium">
                  {transaction.categoryName}
                </Badge>
                <span className="text-sm text-gray-500">
                  {getTransactionTypeText(transaction)}
                </span>
              </div>
              <div>
                {formatCurrencyWithColor(transaction.amount, transaction.type)}
              </div>
            </div>
          </div>
        </div>

        <div className="p-6 space-y-6">
          <div className="grid grid-cols-2 gap-6">
            <InfoField
              icon={<CalendarDays className="h-4 w-4 mr-2" />}
              label="Date"
              value={formatDisplayDate(transaction.transactionDate)}
            />

            <InfoField
              icon={<FileText className="h-4 w-4 mr-2" />}
              label="Notes"
              value={transaction.notes}
              fullWidth
            />
          </div>

          <div className="flex justify-end gap-2 pt-4 border-t mt-6">
            <Button variant="outline" size="sm" onClick={onEdit}>
              <Edit className="h-4 w-4 mr-1" />
              Edit
            </Button>
            <Button variant="destructive" size="sm" onClick={onDelete}>
              <Trash2 className="h-4 w-4 mr-1" />
              Delete
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
};

export default TransactionDetail;
