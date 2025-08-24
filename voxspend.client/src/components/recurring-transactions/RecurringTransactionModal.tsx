/**
 * Recurring Transaction Modal Component
 * Modal for creating and editing recurring transactions
 */

import React, { useEffect, useState } from 'react';
import { useForm, Controller } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { useTranslation } from 'react-i18next';
import {
  RecurringTransaction,
  CreateRecurringTransactionRequest,
  UpdateRecurringTransactionRequest,
  RecurrencePattern,
  RecurringTransactionStatus,
  TransactionType,
  CurrencyCode,
} from '../../types';
import { useRecurringTransactionStore } from '../../stores/recurringTransactionStore';
import { useCategoryStore } from '../../stores/categoryStore';
import { useAccountStore } from '../../stores/accountStore';
import CategorySelectModal from '../categories/CategorySelectModal';
import { AccountSelect } from '../accounts/AccountSelect';
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
} from '../ui/dialog';
import { Button } from '../ui/button';
import { Input } from '../ui/input';
import { Textarea } from '../ui/textarea';
import { Label } from '../ui/label';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '../ui/select';
import { DatePicker } from '../ui/date-picker';
import { CurrencySelect } from '../ui/currency-select';
import { Checkbox } from '../ui/checkbox';
import { Card, CardContent, CardHeader, CardTitle } from '../ui/card';
import { Badge } from '../ui/badge';
import { LoadingState } from '../ui/loading-state';
import {
  Calendar,
  DollarSign,
  RotateCcw,
  AlertCircle,
  Save,
  X,
} from 'lucide-react';

// Create validation schema with i18n
const createRecurringTransactionSchema = (t: (key: string) => string) => z.object({
  name: z.string().min(1, t('nameRequired')).max(200, t('nameTooLong')),
  description: z.string().min(1, t('descriptionRequired')).max(500, t('descriptionTooLong')),
  amount: z.number().min(0.01, t('amountMustBePositive')).max(999999999.99, t('amountTooLarge')),
  currency: z.string().min(1, t('currencyRequired')),
  type: z.nativeEnum(TransactionType),
  categoryId: z.number().min(1, t('categoryRequired')),
  accountId: z.number().min(1, t('accountRequired')),
  pattern: z.nativeEnum(RecurrencePattern),
  recurrenceInterval: z.number().min(1, t('intervalTooSmall')).max(365, t('intervalTooLarge')).optional(),
  startDate: z.string().min(1, t('startDateRequired')),
  endDate: z.string().optional(),
  isInfinite: z.boolean().optional(),
  isEnabled: z.boolean().optional(),
  requiresApproval: z.boolean().optional(),
  daysBeforeNotification: z.number().min(0).max(30).optional(),
  notes: z.string().max(1000, t('notesTooLong')).optional(),
});

type FormData = z.infer<ReturnType<typeof createRecurringTransactionSchema>>;

interface RecurringTransactionModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSuccess: () => void;
  mode: 'create' | 'edit';
  recurringTransaction?: RecurringTransaction;
}

export const RecurringTransactionModal: React.FC<RecurringTransactionModalProps> = ({
  isOpen,
  onClose,
  onSuccess,
  mode,
  recurringTransaction,
}) => {
  const { t } = useTranslation();
  const [isSubmitting, setIsSubmitting] = useState(false);

  const {
    createRecurringTransaction,
    updateRecurringTransaction,
    error,
    clearError,
  } = useRecurringTransactionStore();

  const { categories, fetchCategories } = useCategoryStore();
  const { accounts, fetchAccounts, defaultAccount, fetchDefaultAccount } = useAccountStore();
  
  // Category selection state  
  const [isCategoryModalOpen, setIsCategoryModalOpen] = useState(false);
  const [selectedCategoryId, setSelectedCategoryId] = useState<string | undefined>(
    recurringTransaction?.categoryId?.toString()
  );

  const recurringTransactionSchema = createRecurringTransactionSchema(t);

  const {
    control,
    handleSubmit,
    watch,
    setValue,
    formState: { errors },
    reset,
  } = useForm<FormData>({
    resolver: zodResolver(recurringTransactionSchema),
    defaultValues: {
      name: '',
      description: '',
      amount: 0,
      currency: CurrencyCode.USD,
      type: TransactionType.Expense,
      categoryId: 0,
      accountId: 0,
      pattern: RecurrencePattern.Monthly,
      recurrenceInterval: 1,
      startDate: new Date().toISOString().split('T')[0],
      endDate: '',
      isInfinite: true,
      isEnabled: true,
      requiresApproval: true,
      daysBeforeNotification: 3,
      notes: '',
    },
  });

  // Watch pattern to show/hide interval field
  const watchPattern = watch('pattern');
  const watchType = watch('type');

  // Handle category selection from modal
  const handleCategorySelected = (categoryIds: number[]) => {
    if (categoryIds.length > 0) {
      const categoryId = categoryIds[0]; // Get the first (only) selected category
      setSelectedCategoryId(categoryId.toString());
      setValue("categoryId", categoryId, {
        shouldValidate: true,
        shouldDirty: true
      });
    }
  };

  // Handle account selection and auto-set currency
  const handleAccountChange = (accountId: string) => {
    setValue("accountId", parseInt(accountId), { shouldValidate: true });
    
    // Find the selected account and set its currency
    const selectedAccount = accounts.find(account => account.id.toString() === accountId);
    if (selectedAccount && selectedAccount.currency) {
      setValue("currency", selectedAccount.currency, { shouldValidate: true });
    }
  };

  // Helper function to get category display name (with i18n)
  const getCategoryDisplayName = (categoryName: string) => {
    if (!categoryName) return '';
    const key = categoryName.toLowerCase()
      .replace(/&/g, 'and')
      .replace(/[^a-z0-9]/g, '');
    return t(`categoryNames.${key}`, { defaultValue: categoryName });
  };

  // Fetch data when modal opens
  useEffect(() => {
    if (isOpen) {
      fetchCategories();
      fetchAccounts();
      fetchDefaultAccount();
      clearError();
    }
  }, [isOpen, fetchCategories, fetchAccounts, fetchDefaultAccount, clearError]);

  // Set default account and currency when default account is loaded
  useEffect(() => {
    const currentAccountId = watch("accountId");
    if (defaultAccount && !recurringTransaction && (!currentAccountId || currentAccountId === 0)) {
      setValue("accountId", defaultAccount.id, { shouldValidate: true });
      // Also set the currency from the default account
      if (defaultAccount.currency) {
        setValue("currency", defaultAccount.currency, { shouldValidate: true });
      }
    }
  }, [defaultAccount, recurringTransaction, setValue, watch]);

  // Reset category when transaction type changes
  useEffect(() => {
    if (selectedCategoryId) {
      const currentCategory = categories.find(cat => cat.id.toString() === selectedCategoryId);
      // If a category is selected and its type doesn't match the current transaction type
      if (currentCategory && currentCategory.type !== watchType) {
        setValue("categoryId", 0);
        setSelectedCategoryId(undefined);
      }
    }
  }, [watchType, categories, selectedCategoryId, setValue]);

  // Load data and populate form for edit mode
  useEffect(() => {
    if (mode === 'edit' && recurringTransaction) {
      reset({
        name: recurringTransaction.name,
        description: recurringTransaction.description,
        amount: recurringTransaction.amount,
        currency: recurringTransaction.currency as any,
        type: recurringTransaction.type,
        categoryId: recurringTransaction.categoryId,
        accountId: recurringTransaction.accountId,
        pattern: recurringTransaction.pattern,
        recurrenceInterval: recurringTransaction.recurrenceInterval,
        startDate: recurringTransaction.startDate.split('T')[0],
        requiresApproval: recurringTransaction.requiresApproval,
        daysBeforeNotification: recurringTransaction.daysBeforeNotification,
        notes: recurringTransaction.notes || '',
        // isEnabled: not part of form data - status is handled separately
      });
      setSelectedCategoryId(recurringTransaction.categoryId.toString());
    }
  }, [mode, recurringTransaction, reset]);

  const onSubmit = async (data: FormData) => {
    setIsSubmitting(true);
    try {
      if (mode === 'create') {
        const createRequest: CreateRecurringTransactionRequest = {
          name: data.name,
          description: data.description,
          amount: data.amount,
          currency: data.currency as any,
          type: data.type,
          categoryId: data.categoryId,
          accountId: data.accountId,
          pattern: data.pattern,
          recurrenceInterval: data.recurrenceInterval,
          startDate: data.startDate,
          requiresApproval: data.requiresApproval,
          daysBeforeNotification: data.daysBeforeNotification,
          notes: data.notes,
          // Remove isEnabled from create request - using status instead
        };
        await createRecurringTransaction(createRequest);
      } else {
        const updateRequest: UpdateRecurringTransactionRequest = {
          name: data.name,
          description: data.description,
          amount: data.amount,
          currency: data.currency as any,
          type: data.type,
          categoryId: data.categoryId,
          accountId: data.accountId,
          pattern: data.pattern,
          recurrenceInterval: data.recurrenceInterval || 1,
          requiresApproval: data.requiresApproval || false,
          daysBeforeNotification: data.daysBeforeNotification || 3,
          status: (data.isEnabled ? 'Active' : 'Paused') as RecurringTransactionStatus, // Convert enabled flag to status
          notes: data.notes,
          // Remove isEnabled from update request - using status instead
        };
        await updateRecurringTransaction(recurringTransaction!.id, updateRequest);
      }
      onSuccess();
    } catch (error) {
      console.error('Failed to save recurring transaction:', error);
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleClose = () => {
    clearError();
    reset();
    onClose();
  };

  // Get pattern display name
  const getPatternName = (pattern: RecurrencePattern) => {
    switch (pattern) {
      case RecurrencePattern.Monthly:
        return t('monthly');
      case RecurrencePattern.Quarterly:
        return t('quarterly');
      case RecurrencePattern.SemiAnnually:
        return t('semiAnnually');
      case RecurrencePattern.Annually:
        return t('annually');
      case RecurrencePattern.Custom:
        return t('custom');
      default:
        return t('unknown');
    }
  };

  // Filter categories by transaction type
  const filteredCategories = categories.filter(cat => cat.type === watchType);

  return (
    <>
      <Dialog open={isOpen} onOpenChange={handleClose}>
        <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="flex items-center space-x-2">
              <Calendar className="w-5 h-5" />
              <span>
                {mode === 'create'
                  ? t('createRecurringTransaction')
                  : t('editRecurringTransaction')
                }
              </span>
            </DialogTitle>
          </DialogHeader>

          <form onSubmit={handleSubmit(onSubmit)} className="space-y-6">
            {/* Basic Information */}
            <Card>
              <CardHeader>
                <CardTitle className="text-lg flex items-center space-x-2">
                  <DollarSign className="w-5 h-5" />
                  <span>{t('basicInfo')}</span>
                </CardTitle>
              </CardHeader>
              <CardContent className="space-y-4">
                {/* Name */}
                <div className="space-y-2">
                  <Label htmlFor="name">
                    {t('recurringTransactionName')} *
                  </Label>
                  <Controller
                    name="name"
                    control={control}
                    render={({ field }) => (
                      <Input
                        {...field}
                        id="name"
                        placeholder={t('recurringTransactionNamePlaceholder')}
                        className={errors.name ? 'border-red-500' : ''}
                      />
                    )}
                  />
                  {errors.name && (
                    <p className="text-sm text-red-500">{errors.name.message}</p>
                  )}
                </div>

                {/* Description */}
                <div className="space-y-2">
                  <Label htmlFor="description">
                    {t('recurringTransactionDescription')} *
                  </Label>
                  <Controller
                    name="description"
                    control={control}
                    render={({ field }) => (
                      <Textarea
                        {...field}
                        id="description"
                        placeholder={t('recurringTransactionDescriptionPlaceholder')}
                        className={errors.description ? 'border-red-500' : ''}
                        rows={3}
                      />
                    )}
                  />
                  {errors.description && (
                    <p className="text-sm text-red-500">{errors.description.message}</p>
                  )}
                </div>

                {/* 1. Account */}
                <div className="space-y-2">
                  <Label htmlFor="accountId">
                    {t('recurringTransactionAccount')} *
                  </Label>
                  <Input 
                    type="hidden" 
                    {...control.register("accountId", { valueAsNumber: true })}
                  />
                  <AccountSelect
                    value={watch("accountId").toString()}
                    onValueChange={handleAccountChange}
                    placeholder={t('selectAccount')}
                    showBalance={true}
                  />
                  {errors.accountId && (
                    <p className="text-sm text-red-500">{errors.accountId.message}</p>
                  )}
                </div>

                {/* 2. Amount and Currency (same row) */}
                <div className="grid grid-cols-2 gap-4">
                  <div className="space-y-2">
                    <Label htmlFor="amount">
                      {t('recurringTransactionAmount')} *
                    </Label>
                    <Controller
                      name="amount"
                      control={control}
                      render={({ field }) => (
                        <Input
                          {...field}
                          id="amount"
                          type="number"
                          step="0.01"
                          placeholder="0.00"
                          className={errors.amount ? 'border-red-500' : ''}
                          onChange={(e) => field.onChange(parseFloat(e.target.value) || 0)}
                        />
                      )}
                    />
                    {errors.amount && (
                      <p className="text-sm text-red-500">{errors.amount.message}</p>
                    )}
                  </div>

                  <div className="space-y-2">
                    <Label htmlFor="currency">
                      {t('recurringTransactionCurrency')} *
                    </Label>
                    <Controller
                      name="currency"
                      control={control}
                      render={({ field }) => (
                        <CurrencySelect
                          value={field.value as CurrencyCode}
                          onValueChange={field.onChange}
                          className={errors.currency ? 'border-red-500' : ''}
                        />
                      )}
                    />
                    {errors.currency && (
                      <p className="text-sm text-red-500">{errors.currency.message}</p>
                    )}
                  </div>
                </div>

                {/* 3. Transaction Type and Category (same row) */}
                <div className="grid grid-cols-2 gap-4">
                  <div className="space-y-2">
                    <Label htmlFor="type">
                      {t('recurringTransactionType')} *
                    </Label>
                    <Controller
                      name="type"
                      control={control}
                      render={({ field }) => (
                        <Select value={field.value.toString()} onValueChange={(value) => field.onChange(parseInt(value))}>
                          <SelectTrigger className={errors.type ? 'border-red-500' : ''}>
                            <SelectValue placeholder={t('selectType')} />
                          </SelectTrigger>
                          <SelectContent>
                            <SelectItem value={TransactionType.Expense.toString()}>
                              <div className="flex items-center space-x-2">
                                <span className="w-2 h-2 rounded-full bg-red-500"></span>
                                <span>{t('expense')}</span>
                              </div>
                            </SelectItem>
                            <SelectItem value={TransactionType.Income.toString()}>
                              <div className="flex items-center space-x-2">
                                <span className="w-2 h-2 rounded-full bg-green-500"></span>
                                <span>{t('income')}</span>
                              </div>
                            </SelectItem>
                          </SelectContent>
                        </Select>
                      )}
                    />
                    {errors.type && (
                      <p className="text-sm text-red-500">{errors.type.message}</p>
                    )}
                  </div>

                  <div className="space-y-2">
                    <Label htmlFor="categoryId">
                      {t('recurringTransactionCategory')} *
                    </Label>
                    <Input 
                      type="hidden" 
                      {...control.register("categoryId", { valueAsNumber: true })}
                    />
                    <button
                      type="button"
                      className={`flex items-center w-full h-10 px-3 py-2 border border-border bg-background rounded-md text-left cursor-pointer hover:bg-muted/50 ${errors.categoryId ? "border-destructive" : ""}`}
                      onClick={() => setIsCategoryModalOpen(true)}
                    >
                      {(() => {
                        const selectedCategory = categories.find(cat => cat.id.toString() === selectedCategoryId);
                        return selectedCategory ? (
                          <div className="flex items-center w-full">
                            <div 
                              className="w-5 h-5 rounded-full flex items-center justify-center mr-2 text-white"
                              style={{ backgroundColor: selectedCategory.color || '#e5e7eb' }}
                            >
                              <span className="text-xs">📁</span>
                            </div>
                            <span className="truncate text-foreground">{getCategoryDisplayName(selectedCategory.name)}</span>
                          </div>
                        ) : (
                          <span className="text-muted-foreground">{t('selectCategory')}</span>
                        );
                      })()}
                    </button>
                    {errors.categoryId && (
                      <p className="text-sm text-red-500">{errors.categoryId.message}</p>
                    )}
                  </div>
                </div>

                {/* 4. Enabled Toggle - moved here from approval settings */}
                <div className="flex items-center space-x-2 p-3 bg-muted/50 rounded-lg">
                  <Controller
                    name="isEnabled"
                    control={control}
                    render={({ field }) => (
                      <Checkbox
                        id="isEnabled"
                        checked={field.value}
                        onCheckedChange={field.onChange}
                      />
                    )}
                  />
                  <Label htmlFor="isEnabled" className="text-sm font-medium">
                    {t('enabled')}
                  </Label>
                </div>
              </CardContent>
            </Card>

            {/* Recurrence Settings */}
            <Card>
              <CardHeader>
                <CardTitle className="text-lg flex items-center space-x-2">
                  <RotateCcw className="w-5 h-5" />
                  <span>{t('recurrenceSettings')}</span>
                </CardTitle>
              </CardHeader>
              <CardContent className="space-y-4">
                {/* 4. Recurrence Pattern */}
                <div className="grid grid-cols-2 gap-4">
                  <div className="space-y-2">
                    <Label htmlFor="pattern">
                      {t('recurrencePattern')} *
                    </Label>
                    <Controller
                      name="pattern"
                      control={control}
                      render={({ field }) => (
                        <Select value={field.value.toString()} onValueChange={(value) => field.onChange(parseInt(value))}>
                          <SelectTrigger className={errors.pattern ? 'border-red-500' : ''}>
                            <SelectValue placeholder={t('selectPattern')} />
                          </SelectTrigger>
                          <SelectContent>
                            <SelectItem value={RecurrencePattern.Monthly.toString()}>
                              {getPatternName(RecurrencePattern.Monthly)}
                            </SelectItem>
                            <SelectItem value={RecurrencePattern.Quarterly.toString()}>
                              {getPatternName(RecurrencePattern.Quarterly)}
                            </SelectItem>
                            <SelectItem value={RecurrencePattern.SemiAnnually.toString()}>
                              {getPatternName(RecurrencePattern.SemiAnnually)}
                            </SelectItem>
                            <SelectItem value={RecurrencePattern.Annually.toString()}>
                              {getPatternName(RecurrencePattern.Annually)}
                            </SelectItem>
                            <SelectItem value={RecurrencePattern.Custom.toString()}>
                              {getPatternName(RecurrencePattern.Custom)}
                            </SelectItem>
                          </SelectContent>
                        </Select>
                      )}
                    />
                    {errors.pattern && (
                      <p className="text-sm text-red-500">{errors.pattern.message}</p>
                    )}
                  </div>

                  {watchPattern === RecurrencePattern.Custom && (
                    <div className="space-y-2">
                      <Label htmlFor="recurrenceInterval">
                        {t('interval')} *
                      </Label>
                      <Controller
                        name="recurrenceInterval"
                        control={control}
                        render={({ field }) => (
                          <Input
                            {...field}
                            id="recurrenceInterval"
                            type="number"
                            min="1"
                            max="365"
                            placeholder="1"
                            className={errors.recurrenceInterval ? 'border-red-500' : ''}
                            onChange={(e) => field.onChange(parseInt(e.target.value) || 1)}
                          />
                        )}
                      />
                      {errors.recurrenceInterval && (
                        <p className="text-sm text-red-500">{errors.recurrenceInterval.message}</p>
                      )}
                    </div>
                  )}
                </div>

                {/* 5. Start Date and End Date (same row) */}
                <div className="grid grid-cols-2 gap-4">
                  <div className="space-y-2">
                    <Label htmlFor="startDate">
                      {t('startDate')} *
                    </Label>
                    <Controller
                      name="startDate"
                      control={control}
                      render={({ field }) => (
                        <DatePicker
                          date={field.value ? new Date(field.value) : undefined}
                          onSelect={(date) => field.onChange(date?.toISOString().split('T')[0])}
                          className={errors.startDate ? 'border-red-500' : ''}
                        />
                      )}
                    />
                    {errors.startDate && (
                      <p className="text-sm text-red-500">{errors.startDate.message}</p>
                    )}
                  </div>

                  {!watch('isInfinite') && (
                    <div className="space-y-2">
                      <Label htmlFor="endDate">
                        {t('endDate')}
                      </Label>
                      <Controller
                        name="endDate"
                        control={control}
                        render={({ field }) => (
                          <DatePicker
                            date={field.value ? new Date(field.value) : undefined}
                            onSelect={(date) => field.onChange(date?.toISOString().split('T')[0])}
                            className={errors.endDate ? 'border-red-500' : ''}
                          />
                        )}
                      />
                      {errors.endDate && (
                        <p className="text-sm text-red-500">{errors.endDate.message}</p>
                      )}
                    </div>
                  )}
                </div>

                {/* Infinite End Date Checkbox */}
                <div className="flex items-center space-x-2">
                  <Controller
                    name="isInfinite"
                    control={control}
                    render={({ field }) => (
                      <Checkbox
                        id="isInfinite"
                        checked={field.value}
                        onCheckedChange={(checked) => {
                          field.onChange(checked);
                          if (checked) {
                            setValue('endDate', ''); // Clear end date when infinite is checked
                          }
                        }}
                      />
                    )}
                  />
                  <Label htmlFor="isInfinite" className="text-sm">
                    {t('infinite')} - {t('infiniteDescription')}
                  </Label>
                </div>
              </CardContent>
            </Card>

            {/* Approval Settings */}
            <Card>
              <CardHeader>
                <CardTitle className="text-lg flex items-center space-x-2">
                  <AlertCircle className="w-5 h-5" />
                  <span>{t('approvalSettings')}</span>
                </CardTitle>
              </CardHeader>
              <CardContent className="space-y-4">
                {/* Requires Approval */}
                <div className="flex items-center space-x-2">
                  <Controller
                    name="requiresApproval"
                    control={control}
                    render={({ field }) => (
                      <Checkbox
                        id="requiresApproval"
                        checked={field.value}
                        onCheckedChange={field.onChange}
                      />
                    )}
                  />
                  <Label htmlFor="requiresApproval" className="text-sm">
                    {t('requiresApproval')}
                  </Label>
                </div>

                {/* Notification Days */}
                <div className="space-y-2">
                  <Label htmlFor="daysBeforeNotification">
                    {t('daysBeforeNotification')}
                  </Label>
                  <Controller
                    name="daysBeforeNotification"
                    control={control}
                    render={({ field }) => (
                      <Input
                        {...field}
                        id="daysBeforeNotification"
                        type="number"
                        min="0"
                        max="30"
                        placeholder="3"
                        className={errors.daysBeforeNotification ? 'border-red-500' : ''}
                        value={field.value || ''}
                        onChange={(e) => field.onChange(parseInt(e.target.value) || 0)}
                      />
                    )}
                  />
                  {errors.daysBeforeNotification && (
                    <p className="text-sm text-red-500">{errors.daysBeforeNotification.message}</p>
                  )}
                </div>
              </CardContent>
            </Card>

            {/* Notes */}
            <Card>
              <CardContent className="pt-6">
                <div className="space-y-2">
                  <Label htmlFor="notes">
                    {t('notes')}
                  </Label>
                  <Controller
                    name="notes"
                    control={control}
                    render={({ field }) => (
                      <Textarea
                        {...field}
                        id="notes"
                        placeholder={t('notesPlaceholder')}
                        className={errors.notes ? 'border-red-500' : ''}
                        rows={3}
                      />
                    )}
                  />
                  {errors.notes && (
                    <p className="text-sm text-red-500">{errors.notes.message}</p>
                  )}
                </div>
              </CardContent>
            </Card>

            {/* Error Message */}
            {error && (
              <div className="p-4 bg-red-50 border border-red-200 rounded-lg">
                <p className="text-sm text-red-600">{error}</p>
              </div>
            )}

            {/* Actions */}
            <div className="flex justify-end space-x-4 pt-4">
              <Button type="button" variant="outline" onClick={handleClose}>
                <X className="w-4 h-4 mr-2" />
                {t('cancel')}
              </Button>
              <Button type="submit" disabled={isSubmitting}>
                {isSubmitting ? (
                  <LoadingState size="sm" />
                ) : (
                  <>
                    <Save className="w-4 h-4 mr-2" />
                    {mode === 'create'
                      ? t('createRecurringTransaction')
                      : t('updateRecurringTransaction')
                    }
                  </>
                )}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>

      {/* Category selection modal */}
      <CategorySelectModal
        isOpen={isCategoryModalOpen}
        onClose={() => setIsCategoryModalOpen(false)}
        selectedCategoryIds={selectedCategoryId ? [parseInt(selectedCategoryId)] : []}
        onCategoriesSelected={handleCategorySelected}
        title={t('selectCategory')}
        multiple={false}
        restrictToType={watchType}
      />
    </>
  );
};