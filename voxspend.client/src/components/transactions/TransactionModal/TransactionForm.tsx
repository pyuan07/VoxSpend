import { useState, useEffect } from "react";
import { useForm } from "react-hook-form";
import {
  Transaction,
  CreateTransactionRequest,
  TransactionType,
  CurrencyCodeType,
  CurrencyCode
} from "../../../types";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { DatePicker } from "@/components/ui/date-picker";
import { CheckIcon, ShoppingBag } from "lucide-react";
import { parseDate, getLocalDateString, toLocalISOString } from "@/lib/dateUtils";
import CategorySelectModal from "../../categories/CategorySelectModal";
import { useCategoryStore } from "../../../stores/categoryStore";

interface TransactionFormProps {
  transaction?: Transaction | CreateTransactionRequest;
  onSubmitTransaction: (data: CreateTransactionRequest) => void;
  onCancel: () => void;
  isEditing: boolean;
  defaultCurrency: CurrencyCodeType;
  isSubmitting: boolean;
  hideTitle?: boolean;
}

interface TransactionFormValues {
  description: string;
  amount: number;
  currency: CurrencyCodeType;
  transactionDate: string;
  type: TransactionType;
  categoryId: number | string;
  notes?: string;
}

const TransactionForm = ({
  transaction,
  onSubmitTransaction,
  onCancel,
  isEditing,
  defaultCurrency,
  isSubmitting,
  hideTitle = false
}: TransactionFormProps) => {
  // Use category store to get categories for display
  const { categories } = useCategoryStore();

  // Local state for category selection
  const [isCategoryModalOpen, setIsCategoryModalOpen] = useState(false);
  const [selectedCategoryId, setSelectedCategoryId] = useState<string | undefined>(
    transaction?.categoryId?.toString()
  );

  // Initialize react-hook-form
  const {
    register,
    formState: { errors, isValid },
    reset,
    setValue,
    watch,
    getValues,
  } = useForm<TransactionFormValues>({
    defaultValues: {
      amount: transaction?.amount || 0,
      description: transaction?.description || "",
      categoryId: transaction?.categoryId?.toString() || "",
      transactionDate: transaction?.transactionDate
        ? getLocalDateString(parseDate(transaction.transactionDate))
        : getLocalDateString(new Date()),
      notes: transaction?.notes || "",
      currency: (transaction?.currency as CurrencyCodeType) || defaultCurrency,
      type: transaction?.type !== undefined ? transaction.type : TransactionType.Expense,
    },
    mode: "onChange",
  });

  // Values being watched
  const currentType = watch("type");

  // Handle category selection from modal
  const handleCategorySelected = (categoryIds: number[]) => {
    if (categoryIds.length > 0) {
      const categoryId = categoryIds[0]; // Get the first (only) selected category
      setSelectedCategoryId(categoryId.toString());
      setValue("categoryId", categoryId.toString(), {
        shouldValidate: true,
        shouldDirty: true
      });
    }
  };

  // Reset form when transaction changes
  useEffect(() => {
    if (transaction) {
      reset({
        amount: transaction.amount,
        description: transaction.description,
        categoryId: transaction.categoryId?.toString() || "",
        transactionDate: transaction.transactionDate
          ? getLocalDateString(parseDate(transaction.transactionDate))
          : getLocalDateString(new Date()),
        notes: transaction.notes || "",
        currency: (transaction.currency as CurrencyCodeType) || defaultCurrency,
        type: transaction.type !== undefined ? transaction.type : TransactionType.Expense,
      });
      setSelectedCategoryId(transaction.categoryId?.toString());
    } else {
      // For new transactions, set the default currency
      setValue("currency", defaultCurrency);
    }
  }, [transaction, reset, defaultCurrency, setValue]);
  
  // Reset category when transaction type changes
  useEffect(() => {
    if (selectedCategoryId) {
      const currentCategory = categories.find(cat => cat.id.toString() === selectedCategoryId);
      // If a category is selected and its type doesn't match the current transaction type
      if (currentCategory && currentCategory.type !== currentType) {
        setValue("categoryId", "");
        setSelectedCategoryId(undefined);
      }
    }
  }, [currentType, categories, selectedCategoryId, setValue]);

  // Handle submit action
  const handleSubmit = () => {
    if (!isValid) return;
    
    const formValues = getValues();
    
    // Convert date string to standardized UTC ISO string
    const transactionDate = parseDate(formValues.transactionDate);
    const utcIsoString = toLocalISOString(transactionDate);
    
    const newTransaction: CreateTransactionRequest = {
      ...formValues,
      amount: parseFloat(formValues.amount.toString()),
      categoryId: Number(formValues.categoryId),
      transactionDate: utcIsoString,
    };
    
    onSubmitTransaction(newTransaction);
  };

  // Selected category object
  const selectedCategory = categories.find(
    (cat) => cat.id.toString() === selectedCategoryId
  );

  return (
    <>
      <div className={`bg-gray-50 border rounded-md p-4 ${isEditing ? 'border-blue-300 bg-blue-50' : ''}`}>
        {!hideTitle && (
          <h3 className="text-sm font-medium text-gray-500 mb-3">
            {isEditing ? "Edit Transaction" : "New Transaction"}
          </h3>
        )}
        
        <form className="space-y-4">
          {/* Description */}
          <div className="space-y-2">
            <Label htmlFor="description">Description</Label>
            <Input
              id="description"
              type="text"
              placeholder="E.g., Grocery shopping, Salary payment"
              {...register("description", {
                required: "Description is required",
                maxLength: { value: 100, message: "Description is too long" },
              })}
              className={`h-10 ${errors.description ? "border-red-300" : ""}`}
            />
            {errors.description && (
              <p className="text-sm text-red-600">{errors.description.message}</p>
            )}
          </div>

          <div className="grid grid-cols-2 gap-4">
            {/* Transaction Type */}
            <div className="space-y-2">
              <Label htmlFor="type">Type</Label>
              <Select
                value={watch("type").toString()}
                onValueChange={(value) => {
                  setValue("type", parseInt(value) as TransactionType, {
                    shouldValidate: true,
                    shouldDirty: true
                  });
                }}
              >
                <SelectTrigger 
                  id="type" 
                  className={`h-10 ${
                    watch("type") === TransactionType.Expense 
                      ? 'text-red-600' 
                      : 'text-green-600'
                  }`}
                >
                  <SelectValue placeholder="Select type" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value={TransactionType.Expense.toString()}>Expense</SelectItem>
                  <SelectItem value={TransactionType.Income.toString()}>Income</SelectItem>
                </SelectContent>
              </Select>
            </div>

            {/* Category */}
            <div className="space-y-2">
              <Label htmlFor="category">Category</Label>
              <Input 
                type="hidden" 
                {...register("categoryId", { 
                  required: "Category is required" 
                })} 
              />
              <button
                type="button"
                className={`flex items-center w-full h-10 px-3 py-2 border rounded-md text-left cursor-pointer hover:bg-gray-50 ${errors.categoryId ? "border-red-300" : ""}`}
                onClick={() => setIsCategoryModalOpen(true)}
              >
                {selectedCategory ? (
                  <div className="flex items-center w-full">
                    <div 
                      className="w-5 h-5 rounded-full flex items-center justify-center mr-2 text-white"
                      style={{ backgroundColor: selectedCategory.color || '#e5e7eb' }}
                    >
                      <ShoppingBag className="h-4 w-4" />
                    </div>
                    <span className="truncate">{selectedCategory.name}</span>
                  </div>
                ) : (
                  <span className="text-gray-500">Select a category</span>
                )}
              </button>
              {errors.categoryId && (
                <p className="text-sm text-red-600">{errors.categoryId.message}</p>
              )}
            </div>
          </div>

          {/* Amount */}
          <div className="space-y-2">
            <Label htmlFor="amount">Amount</Label>
            <div className="relative">
              <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                <span className="text-gray-500 min-w-[24px] inline-block text-right">
                  {CurrencyCode[watch("currency")]?.symbol || '$'}
                </span>
              </div>
              <Input
                id="amount"
                type="number"
                step="0.01"
                placeholder="0.00"
                {...register("amount", {
                  required: "Amount is required",
                  min: { value: 0.01, message: "Amount must be greater than 0" },
                  valueAsNumber: true,
                })}
                className={`h-10 pl-12 pr-24 ${errors.amount ? "border-red-300" : ""}`}
              />
              <div className="absolute inset-y-0 right-0 flex items-center">
                <Select
                  value={watch("currency")}
                  onValueChange={(value) => {
                    setValue("currency", value as CurrencyCodeType, {
                      shouldValidate: true,
                      shouldDirty: true
                    });
                  }}
                >
                  <SelectTrigger id="currency" className="h-10 border-0 focus:ring-0 pr-3 w-20 sm:w-24">
                    <SelectValue placeholder="USD" />
                  </SelectTrigger>
                  <SelectContent className="max-h-[200px]">
                    {Object.keys(CurrencyCode).map((code) => (
                      <SelectItem key={code} value={code}>
                        {code}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
            </div>
            {errors.amount && (
              <p className="text-sm text-red-600">{errors.amount.message}</p>
            )}
          </div>

          {/* Date */}
          <div className="space-y-2">
            <Label htmlFor="transactionDate">Date</Label>
            <Input
              type="hidden"
              id="transactionDate"
              {...register("transactionDate", {
                required: "Date is required",
              })}
            />
            <div className={errors.transactionDate ? "border-red-300" : ""}>
              <DatePicker 
                date={parseDate(watch("transactionDate"))}
                onSelect={(date: Date) => {
                  setValue("transactionDate", getLocalDateString(date), {
                    shouldValidate: true,
                    shouldDirty: true,
                  });
                }}
              />
            </div>
            {errors.transactionDate && (
              <p className="text-sm text-red-600">
                {errors.transactionDate.message}
              </p>
            )}
          </div>

          {/* Notes */}
          <div className="space-y-2">
            <Label htmlFor="notes">Notes (Optional)</Label>
            <Textarea
              id="notes"
              rows={2}
              placeholder="Additional notes about this transaction..."
              {...register("notes")}
            />
          </div>

          {/* Add/Update Button */}
          <div className="flex justify-center space-x-2">
            {isEditing ? (
              <>
                <Button
                  type="button"
                  variant="outline"
                  onClick={onCancel}
                  className="flex-1"
                >
                  Cancel Edit
                </Button>
                <Button
                  type="button"
                  variant="default"
                  disabled={!isValid || isSubmitting}
                  onClick={handleSubmit}
                  className="flex-1 bg-blue-600 hover:bg-blue-700"
                >
                  <CheckIcon className="h-4 w-4 mr-2" />
                  Update Transaction
                </Button>
              </>
            ) : (
              <div className="grid grid-cols-2 gap-2 w-full">
                <Button
                  type="button"
                  variant="outline"
                  onClick={onCancel}
                >
                  Cancel
                </Button>
                <Button
                  type="button"
                  disabled={!isValid || isSubmitting}
                  onClick={handleSubmit}
                  variant="default"
                >
                  Add Transaction
                </Button>
              </div>
            )}
          </div>
        </form>
      </div>

      {/* Category selection modal */}
      <CategorySelectModal
        isOpen={isCategoryModalOpen}
        onClose={() => setIsCategoryModalOpen(false)}
        selectedCategoryIds={selectedCategoryId ? [parseInt(selectedCategoryId)] : []}
        onCategoriesSelected={handleCategorySelected}
        title="Select Category"
        multiple={false}
        restrictToType={currentType}
      />
    </>
  );
};

export default TransactionForm; 