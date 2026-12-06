import { useState, useEffect } from "react";
import { useForm } from "react-hook-form";
import {
  Transaction,
  CreateTransactionRequest,
  TransactionType,
  CurrencyCodeType,
  Tag
} from "../../../types";
import { CurrencyCode, getCurrencySymbol, getCommonCurrencies } from "../../../types/currency";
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
import { TagInput } from "@/components/ui/tag-input";
import { CheckIcon } from "lucide-react";
import { renderIcon } from "@/lib/iconRenderer";
import { parseDate, getLocalDateString, toLocalISOString, getTodayInUserTimezone } from "@/lib/dateUtils";
import CategorySelectModal from "../../categories/CategorySelectModal";
import { useCategoryStore } from "../../../stores/categoryStore";
import { useTagStore } from "../../../stores/tagStore";
import { useTranslation } from "react-i18next";
import { AccountSelect } from "../../accounts/AccountSelect";
import { useAccountStore } from "../../../stores/accountStore";
import currencyService from "../../../services/api/currencyService";
import { formatCrossCurrencyDisplay } from "../../../lib/currencyDisplay";
import { categoryDisplayName } from "@/lib/categoryName";
import { isPositive } from "@/lib/money";
import { useLatestCallback } from "@/hooks/useLatestCallback";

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
  accountId: number | string;
  notes?: string;
  tags?: Tag[];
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
  const { t } = useTranslation();
  
  // Use category store to get categories for display
  const { categories } = useCategoryStore();
  
  // Initialize tag store
  const { getTags } = useTagStore();

  // Initialize account store
  const { defaultAccount, fetchDefaultAccount, accounts } = useAccountStore();

  // Local state for category selection
  const [isCategoryModalOpen, setIsCategoryModalOpen] = useState(false);
  const [selectedCategoryId, setSelectedCategoryId] = useState<string | undefined>(
    transaction?.categoryId?.toString()
  );
  
  // Exchange rate state for cross-currency transactions
  const [exchangeRate, setExchangeRate] = useState<string>('');
  const [accountAmount, setAccountAmount] = useState<string>('');
  const [rateMode, setRateMode] = useState<'rate' | 'amount'>('rate');
  
  // Local state for tags
  const [selectedTags, setSelectedTags] = useState<Tag[]>(
    (transaction as Transaction)?.tags || []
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
      accountId: (transaction as Transaction)?.accountId?.toString() || "",
      transactionDate: transaction?.transactionDate
        ? getLocalDateString(parseDate(transaction.transactionDate))
        : getLocalDateString(getTodayInUserTimezone()),
      notes: transaction?.notes || "",
      currency: (transaction?.currency as CurrencyCodeType) || defaultCurrency,
      type: transaction?.type !== undefined ? transaction.type : TransactionType.Expense,
      tags: (transaction as Transaction)?.tags || [],
    },
    mode: "onChange",
  });

  // Values being watched
  const currentType = watch("type");
  const currentAccountId = watch("accountId");
  const currentCurrency = watch("currency");
  // Another currency than the account, and no amount charged to it yet: can't be saved (never 1:1)
  const conversionAccount = accounts.find((acc) => acc.id.toString() === currentAccountId);
  const conversionIncomplete =
    !!conversionAccount && !!currentCurrency && conversionAccount.currency !== currentCurrency && !isPositive(Number.parseFloat(accountAmount));
  const currentAmount = watch("amount");

  // Fetch exchange rate when account and transaction currencies differ
  const onCurrencyPairChanged = useLatestCallback(() => {
    const selectedAccount = accounts.find(acc => acc.id.toString() === currentAccountId);
    if (selectedAccount && currentCurrency && selectedAccount.currency !== currentCurrency) {
      // Different currencies - fetch real rate from API
      void fetchExchangeRateForTransaction(selectedAccount.currency, currentCurrency);
    } else if (selectedAccount && currentCurrency && selectedAccount.currency === currentCurrency) {
      // Same currency - clear exchange rate
      setExchangeRate('');
      setAccountAmount('');
    }
  });
  useEffect(() => { onCurrencyPairChanged(); }, [currentAccountId, currentCurrency, accounts, onCurrencyPairChanged]);

  const fetchExchangeRateForTransaction = async (accountCurrency: string, transactionCurrency: string) => {
    try {
      // Get rate in the direction: 1 accountCurrency = X transactionCurrency
      // This matches our UI input format: "1 SGD = ? TWD"
      const rateData = await currencyService.getExchangeRate(accountCurrency, transactionCurrency);
      if (rateData.isAvailable && rateData.rate) {
        setExchangeRate(rateData.rate.toFixed(4));
        updateTransactionCalculatedValues(currentAmount?.toString() || '', rateData.rate.toFixed(4), '');
      } else {
        // No rate: never assume 1:1. Ask for the amount the account was charged instead.
        setExchangeRate('');
        setAccountAmount('');
        setRateMode('amount');
      }
    } catch (error) {
      console.error('Error fetching exchange rate for transaction:', error);
      setExchangeRate('');
      setAccountAmount('');
      setRateMode('amount');
    }
  };

  // Update calculated values based on current mode
  const updateTransactionCalculatedValues = (transactionAmount: string, rate: string, accAmount: string) => {
    const amountNum = Number.parseFloat(transactionAmount) || 0;
    const rateNum = Number.parseFloat(rate) || 0;
    const accAmountNum = Number.parseFloat(accAmount) || 0;

    if (rateMode === 'rate' && amountNum > 0 && rateNum > 0) {
      // Calculate account amount from rate: account_amount = transaction_amount / rate
      // If 1 SGD = 125 JPY, then SGD amount = JPY amount / 125
      setAccountAmount((amountNum / rateNum).toFixed(2));
    } else if (rateMode === 'amount' && amountNum > 0 && accAmountNum > 0) {
      // Calculate rate from account amount: rate = transaction_amount / account_amount
      // If 5000 JPY costs 40 SGD, then 1 SGD = 5000/40 = 125 JPY
      const calculatedRate = amountNum / accAmountNum;
      setExchangeRate(calculatedRate.toFixed(4));
    }
  };

  // Handle rate input changes
  const handleTransactionRateChange = (value: string) => {
    setExchangeRate(value);
    updateTransactionCalculatedValues(currentAmount?.toString() || '', value, accountAmount);
  };

  // Handle account amount input changes
  const handleAccountAmountChange = (value: string) => {
    setAccountAmount(value);
    updateTransactionCalculatedValues(currentAmount?.toString() || '', exchangeRate, value);
  };

  // Update calculations when transaction amount changes
  const onAmountChanged = useLatestCallback(() => {
    if (exchangeRate && currentAmount) {
      updateTransactionCalculatedValues(currentAmount.toString(), exchangeRate, accountAmount);
    }
  });
  useEffect(() => { onAmountChanged(); }, [currentAmount, onAmountChanged]);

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

  // Handle account selection and auto-set currency
  const handleAccountChange = (accountId: string) => {
    setValue("accountId", accountId, { shouldValidate: true });
    
    // Find the selected account and set its currency
    const selectedAccount = accounts.find(account => account.id.toString() === accountId);
    if (selectedAccount && selectedAccount.currency) {
      setValue("currency", selectedAccount.currency as CurrencyCodeType, { shouldValidate: true });
    }
  };

  // Load tags and default account when component mounts
  useEffect(() => {
    void getTags();
    void fetchDefaultAccount();
  }, [getTags, fetchDefaultAccount]);

  // Set default account and currency when default account is loaded
  useEffect(() => {
    const currentAccountId = watch("accountId");
    if (defaultAccount && !transaction && (!currentAccountId || currentAccountId === "")) {
      setValue("accountId", defaultAccount.id.toString(), { shouldValidate: true });
      // Also set the currency from the default account
      if (defaultAccount.currency) {
        setValue("currency", defaultAccount.currency as CurrencyCodeType, { shouldValidate: true });
      }
    }
  }, [defaultAccount, transaction, setValue, watch]);

  // Reset form when transaction changes
  useEffect(() => {
    if (transaction) {
      const transactionTags = (transaction as Transaction)?.tags || [];
      reset({
        amount: transaction.amount,
        description: transaction.description,
        categoryId: transaction.categoryId?.toString() || "",
        accountId: (transaction as Transaction)?.accountId?.toString() || "",
        transactionDate: transaction.transactionDate
          ? getLocalDateString(parseDate(transaction.transactionDate))
          : getLocalDateString(getTodayInUserTimezone()),
        notes: transaction.notes || "",
        currency: (transaction.currency as CurrencyCodeType) || defaultCurrency,
        type: transaction.type !== undefined ? transaction.type : TransactionType.Expense,
        tags: transactionTags,
      });
      setSelectedCategoryId(transaction.categoryId?.toString());
      setSelectedTags(transactionTags);
    } else {
      // For new transactions, set the default currency and clear tags
      setValue("currency", defaultCurrency);
      setSelectedTags([]);
    }
  }, [transaction, reset, defaultCurrency, setValue, getTags]);
  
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
    if (!isValid || conversionIncomplete) return;
    
    const formValues = getValues();
    
    // The transactionDate is already a string in YYYY-MM-DD format
    // We need to convert it to a Date object and then to UTC ISO string
    const transactionDate = formValues.transactionDate 
      ? parseDate(formValues.transactionDate)
      : getTodayInUserTimezone();
    const utcIsoString = toLocalISOString(transactionDate);
    
    // Check if this is a cross-currency transaction
    const selectedAccount = accounts.find(acc => acc.id.toString() === formValues.accountId);
    const requiresConversion = selectedAccount && formValues.currency && selectedAccount.currency !== formValues.currency;
    
    const newTransaction: CreateTransactionRequest = {
      ...formValues,
      amount: Number.parseFloat(formValues.amount.toString()),
      categoryId: Number(formValues.categoryId),
      accountId: Number(formValues.accountId),
      transactionDate: utcIsoString,
      tagIds: selectedTags.map(tag => tag.id),
      // Include cross-currency fields if needed
      ...(requiresConversion && {
        originalCurrency: selectedAccount?.currency as CurrencyCodeType,
        originalAmount: Number.parseFloat(accountAmount) || undefined,
        exchangeRate: Number.parseFloat(exchangeRate) || undefined
      })
    };
    
    onSubmitTransaction(newTransaction);
  };

  // Selected category object
  const selectedCategory = categories.find(
    (cat) => cat.id.toString() === selectedCategoryId
  );

  return (
    <>
      <div>
        {!hideTitle && (
          <h3 className="text-sm font-medium text-muted-foreground mb-3">
            {isEditing ? t('editTransaction') : t('addNewTransaction')}
          </h3>
        )}
        
        <form className="space-y-4">
          {/* Description */}
          <div className="space-y-2">
            <Label htmlFor="description" className="text-foreground">{t('description')}</Label>
            <Input
              id="description"
              type="text"
              placeholder={t('descriptionPlaceholder') || "E.g., Grocery shopping, Salary payment"}
              {...register("description", {
                required: t('descriptionRequired'),
                maxLength: { value: 100, message: t('descriptionTooLong') },
              })}
              className={`h-10 ${errors.description ? "border-destructive" : ""}`}
            />
            {errors.description && (
              <p className="text-sm text-destructive">{errors.description.message}</p>
            )}
          </div>

          <div className="grid grid-cols-2 gap-4">
            {/* Transaction Type */}
            <div className="space-y-2">
              <Label className="text-foreground">{t('type')}</Label>
              {/* Expense / income as a two-way switch rather than a red/green dropdown */}
              <div id="type" role="radiogroup" aria-label={t('type')} className="grid h-10 grid-cols-2 gap-1 rounded-md border border-input bg-background p-1">
                {[TransactionType.Expense, TransactionType.Income].map((type) => {
                  const checked = watch("type") === type;
                  return (
                    <button
                      key={type}
                      type="button"
                      role="radio"
                      aria-checked={checked}
                      onClick={() =>
                        setValue("type", type, { shouldValidate: true, shouldDirty: true })
                      }
                      className={`min-h-0 rounded text-sm font-medium transition-colors ${
                        checked ? "bg-primary text-primary-foreground" : "text-muted-foreground hover:bg-muted"
                      }`}
                    >
                      {type === TransactionType.Expense ? t('expense') : t('income')}
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Category */}
            <div className="space-y-2">
              <Label htmlFor="category" className="text-foreground">{t('category')}</Label>
              <Input 
                type="hidden" 
                {...register("categoryId", { 
                  required: t('categoryRequired') 
                })} 
              />
              <button
                type="button"
                className={`flex items-center w-full h-10 px-3 py-2 border border-border bg-background rounded-md text-left cursor-pointer hover:bg-muted/50 ${errors.categoryId ? "border-destructive" : ""}`}
                onClick={() => setIsCategoryModalOpen(true)}
              >
                {selectedCategory ? (
                  <div className="flex items-center w-full">
                    <div 
                      className="w-5 h-5 rounded-full flex items-center justify-center mr-2 text-white"
                      style={{ backgroundColor: selectedCategory.color || '#e5e7eb' }}
                    >
                      {renderIcon(selectedCategory.icon, selectedCategory.type, "h-3 w-3 text-white")}
                    </div>
                    <span className="truncate text-foreground">{categoryDisplayName(t, selectedCategory.name)}</span>
                  </div>
                ) : (
                  <span className="text-muted-foreground">{t('selectCategory')}</span>
                )}
              </button>
              {errors.categoryId && (
                <p className="text-sm text-destructive">{errors.categoryId.message}</p>
              )}
            </div>
          </div>

          {/* Account */}
          <div className="space-y-2">
            <Label htmlFor="account" className="text-foreground">{t('account')} *</Label>
            <Input 
              type="hidden" 
              {...register("accountId", { 
                required: t('accountRequired') 
              })} 
            />
            <AccountSelect
              value={watch("accountId")}
              onValueChange={handleAccountChange}
              placeholder={t('selectAccount')}
              showBalance={true}
            />
            {errors.accountId && (
              <p className="text-sm text-destructive">{errors.accountId.message}</p>
            )}
          </div>

          {/* Amount */}
          <div className="space-y-2">
            <Label htmlFor="amount" className="text-foreground">{t('amount')}</Label>
            <div className="relative">
              <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                <span className="text-muted-foreground min-w-[24px] inline-block text-right">
                  {getCurrencySymbol(watch("currency") as CurrencyCode) || '$'}
                </span>
              </div>
              <Input
                id="amount"
                type="number"
                step="0.01"
                placeholder="0.00"
                {...register("amount", {
                  required: t('amountRequired'),
                  min: { value: 0.01, message: t('amountMustBePositive') },
                  valueAsNumber: true,
                })}
                className={`h-10 pl-12 pr-24 ${errors.amount ? "border-destructive" : ""}`}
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
                    {getCommonCurrencies().map((code) => (
                      <SelectItem key={code} value={code}>
                        {code}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
            </div>
            {errors.amount && (
              <p className="text-sm text-destructive">{errors.amount.message}</p>
            )}
          </div>

          {/* Exchange Rate/Amount Selection for cross-currency transactions */}
          {(() => {
            const selectedAccount = accounts.find(acc => acc.id.toString() === currentAccountId);
            const requiresConversion = selectedAccount && currentCurrency && selectedAccount.currency !== currentCurrency;
            
            if (!requiresConversion) return null;
            
            return (
              <div className="space-y-4 p-4 border border-primary/30 bg-primary/10 rounded-lg">
                <div className="flex items-center gap-4">
                  <h4 className="font-medium text-sm">{t('currencyConversion')}:</h4>
                  <div className="flex items-center gap-2">
                    <label className="flex items-center gap-1 text-xs">
                      <input
                        type="radio"
                        name="transactionRateMode"
                        checked={rateMode === 'rate'}
                        onChange={() => setRateMode('rate')}
                        className="text-xs"
                      />
                      {t('setRate')}
                    </label>
                    <label className="flex items-center gap-1 text-xs">
                      <input
                        type="radio"
                        name="transactionRateMode"
                        checked={rateMode === 'amount'}
                        onChange={() => setRateMode('amount')}
                        className="text-xs"
                      />
                      {t('setAmount')}
                    </label>
                  </div>
                </div>

                <div className="grid grid-cols-2 gap-4">
                  {/* Exchange Rate Input */}
                  <div className="space-y-2">
                    <Label htmlFor="transactionExchangeRate" className="text-sm">
                      {t('exchangeRate')}
                      <span className="text-muted-foreground ml-1 text-xs">
                        (1 {selectedAccount.currency} = ? {currentCurrency})
                      </span>
                    </Label>
                    <Input
                      id="transactionExchangeRate"
                      type="number"
                      step="0.0001"
                      min="0.0001"
                      value={exchangeRate}
                      onChange={(e) => handleTransactionRateChange(e.target.value)}
                      placeholder={t("ui.transaction.rate")}
                      disabled={rateMode === 'amount'}
                      className={rateMode === 'amount' ? 'bg-muted' : ''}
                    />
                  </div>

                  {/* Account Amount Input */}
                  <div className="space-y-2">
                    <Label htmlFor="transactionAccountAmount" className="text-sm">
                      {t('accountDeducted')}
                      <span className="text-muted-foreground ml-1 text-xs">
                        ({selectedAccount.currency})
                      </span>
                    </Label>
                    <Input
                      id="transactionAccountAmount"
                      type="number"
                      step="0.01"
                      min="0.01"
                      value={accountAmount}
                      onChange={(e) => handleAccountAmountChange(e.target.value)}
                      placeholder={t("ui.transaction.amount")}
                      disabled={rateMode === 'rate'}
                      className={rateMode === 'rate' ? 'bg-muted' : ''}
                    />
                    {conversionIncomplete && !exchangeRate && (
                      <p className="text-xs text-warning">{t('ux.draftMissing.charged')}</p>
                    )}
                  </div>
                </div>

                {/* Transaction Preview */}
                {!!currentAmount && currentAmount > 0 && (
                  <div className="bg-card p-3 rounded border">
                    <div className="text-sm font-medium text-foreground mb-1">
                      {t('transactionPreview')}:
                    </div>
                    {(() => {
                      // Safely handle NaN and invalid values
                      const safeAmount = Number.isNaN(currentAmount) ? 0 : currentAmount;
                      const safeAccountAmount = Number.parseFloat(accountAmount) || 0;
                      const safeExchangeRate = Number.parseFloat(exchangeRate) || 0;
                      
                      // Only show preview if we have valid amounts
                      if (safeAmount <= 0) {
                        return <div className="text-xs text-muted-foreground">{t('enterAmount')}</div>;
                      }
                      
                      const display = formatCrossCurrencyDisplay(
                        safeAmount,
                        currentCurrency,
                        safeAccountAmount,
                        selectedAccount.currency,
                        safeExchangeRate,
                        { showAccountInfo: true, showExchangeRate: true }
                      );
                      
                      return (
                        <div className="space-y-1">
                          <div className="text-sm font-semibold text-primary">
                            {display.primary}
                          </div>
                          {display.secondary && (
                            <div className="text-xs text-muted-foreground">
                              {display.secondary}
                            </div>
                          )}
                          {display.rate && (
                            <div className="text-xs text-muted-foreground">
                              {display.rate}
                            </div>
                          )}
                        </div>
                      );
                    })()}
                  </div>
                )}
              </div>
            );
          })()}

          {/* Date */}
          <div className="space-y-2">
            <Label htmlFor="transactionDate" className="text-foreground">{t('date')}</Label>
            <Input
              type="hidden"
              id="transactionDate"
              {...register("transactionDate", {
                required: t('dateRequired'),
                validate: (value) => {
                  if (!value) return t('dateRequired');
                  // Ensure the date string is in correct format and valid
                  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) {
                    return 'Invalid date format';
                  }
                  const [year] = value.split('-').map(Number);
                  if (year < 1900 || year > 2100) {
                    return 'Invalid year';
                  }
                  return true;
                }
              })}
            />
            <div className={errors.transactionDate ? "border-destructive" : ""}>
              <DatePicker 
                date={parseDate(watch("transactionDate"))}
                onSelect={(date: Date) => {
                  if (date && !Number.isNaN(date.getTime())) {
                    setValue("transactionDate", getLocalDateString(date), {
                      shouldValidate: true,
                      shouldDirty: true,
                    });
                  }
                }}
              />
            </div>
            {errors.transactionDate && (
              <p className="text-sm text-destructive">
                {errors.transactionDate.message}
              </p>
            )}
          </div>

          {/* Notes */}
          <div className="space-y-2">
            <Label htmlFor="notes" className="text-foreground">{t('notes')} ({t('optional')})</Label>
            <Textarea
              id="notes"
              rows={2}
              placeholder={t("ui.transaction.notesPlaceholder")}
              {...register("notes")}
            />
          </div>

          {/* Tags */}
          <div className="space-y-2">
            <Label className="text-foreground">{t("ui.tags.label")} ({t('optional')})</Label>
            <TagInput
              value={selectedTags}
              onChange={setSelectedTags}
              placeholder={t("ui.tags.addPlaceholder")}
              maxTags={5}
              allowCreate={true}
            />
          </div>

          {/* Add/Update buttons: pinned to the bottom of the sheet on phones (EditTransactionModal scrolls the form) */}
          <div className="sticky bottom-0 z-10 -mx-6 -mb-6 mt-2 flex gap-2 border-t border-border bg-card px-6 py-3 pb-[max(env(safe-area-inset-bottom),0.75rem)] [&>*]:flex-1 sm:static sm:mx-0 sm:mb-0 sm:border-0 sm:bg-transparent sm:p-0 sm:pb-0">
            {isEditing ? (
              <>
                <Button
                  type="button"
                  variant="outline"
                  onClick={onCancel}
                  className="flex-1"
                >
                  {t('cancel')}
                </Button>
                <Button
                  type="button"
                  variant="default"
                  disabled={!isValid || conversionIncomplete || isSubmitting}
                  onClick={handleSubmit}
                  className="flex-1 bg-primary hover:bg-primary/90"
                >
                  <CheckIcon className="mr-2 hidden h-4 w-4 sm:inline" aria-hidden />
                  {t('updateTransaction')}
                </Button>
              </>
            ) : (
              <div className="grid grid-cols-2 gap-2 w-full">
                <Button
                  type="button"
                  variant="outline"
                  onClick={onCancel}
                >
                  {t('cancel')}
                </Button>
                <Button
                  type="button"
                  disabled={!isValid || conversionIncomplete || isSubmitting}
                  onClick={handleSubmit}
                  variant="default"
                >
                  {t('addTransaction')}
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
        selectedCategoryIds={selectedCategoryId ? [Number.parseInt(selectedCategoryId)] : []}
        onCategoriesSelected={handleCategorySelected}
        title={t('selectCategory')}
        multiple={false}
        restrictToType={currentType}
      />
    </>
  );
};

export default TransactionForm; 