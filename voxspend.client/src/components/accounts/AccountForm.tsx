import React, { useState, useEffect, useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import * as z from 'zod';
import { Account, AccountType, CreateAccountRequest, CurrencyCode, UpdateAccountRequest } from '../../types';
import { 
  Dialog, 
  DialogContent, DialogFooter, 
  DialogHeader, 
  DialogTitle,
  Button,
  Input,
  Label,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Textarea,
  CurrencySelect,
  useToast
} from '../ui';
import accountService from '../../services/api/accountService';
import { getErrorMessage } from '@/lib/errors';
import { useUserStore } from '@/stores/userStore';
import { accountTypeKey } from '@/lib/money';
import { useLatestCallback } from '@/hooks/useLatestCallback';

const createAccountFormSchema = (t: (key: string) => string) =>
  z.object({
    name: z.string().min(1, t('validation.accountNameRequired')).max(100, t('validation.nameTooLong')),
    description: z.string().optional(),
    type: z.enum(AccountType),
    // Negative for what a credit card or loan owes.
    balance: z.number(),
    currency: z.string().min(3, t('currencyRequired')),
    icon: z.string().default('wallet'),
    color: z.string().regex(/^#[0-9A-F]{6}$/i, t('validation.invalidColor')).default('#6366f1'),
    isDefault: z.boolean().default(false),
  });

type AccountFormData = z.infer<ReturnType<typeof createAccountFormSchema>>;

interface AccountFormProps {
  account?: Account;
  isOpen: boolean;
  onClose: () => void;
  onSuccess: (account: Account) => void;
}

export const AccountForm: React.FC<AccountFormProps> = ({
  account,
  isOpen,
  onClose,
  onSuccess
}) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const accountFormSchema = useMemo(() => createAccountFormSchema(t), [t]);
  const [isLoading, setIsLoading] = useState(false);
  const isEditing = !!account;
  // New accounts start in the user's own currency, not USD.
  const userCurrency = useUserStore((state) => state.profile?.defaultCurrency);

  const defaultValues: Partial<AccountFormData> = {
    name: account?.name || '',
    description: account?.description || '',
    type: account?.type || AccountType.Checking,
    balance: account?.balance || 0,
    currency: account?.currency || userCurrency || 'USD',
    icon: account?.icon || 'wallet',
    color: account?.color || '#6366f1',
    isDefault: account?.isDefault || false,
  };

  const {
    register,
    handleSubmit,
    watch,
    setValue,
    formState: { errors, dirtyFields },
    reset
  } = useForm<z.input<typeof accountFormSchema>, unknown, AccountFormData>({
    resolver: zodResolver(accountFormSchema),
    defaultValues
  });

  // const watchedType = watch('type'); // Unused for now
  const watchedColor = watch('color');

  // Update form when account prop changes (for editing)
  const resetForm = useLatestCallback(() => {
    if (account && isOpen) {
      const formData = {
        name: account.name,
        description: account.description || '',
        type: account.type,
        balance: account.balance,
        currency: account.currency,
        icon: account.icon,
        color: account.color,
        isDefault: account.isDefault,
      };
      reset(formData);
    } else if (!account && isOpen) {
      // Reset to default values for new account
      reset(defaultValues);
    }
  });
  useEffect(() => { resetForm(); }, [account, isOpen, resetForm]);

  const handleClose = () => {
    reset();
    onClose();
  };

  const onSubmit = async (data: AccountFormData) => {
    setIsLoading(true);
    try {
      let result: Account;

      if (isEditing && account) {
        const { balance, ...fields } = data;
        const updateData: UpdateAccountRequest = {
          ...fields,
          // Only a balance the user changed: transactions saved since the form opened may have moved it.
          ...(dirtyFields.balance ? { balance } : {}),
          currency: data.currency as CurrencyCode,
          isActive: true, // Assume active when updating
        };
        result = await accountService.updateAccount(account.id, updateData);
      } else {
        const createData: CreateAccountRequest = { ...data, currency: data.currency as CurrencyCode };
        result = await accountService.createAccount(createData);
      }

      onSuccess(result);
      handleClose();
    } catch (error: unknown) {
      console.error('Failed to save account:', error);
      toast({
        title: t('error', 'Error'),
        description: getErrorMessage(error, t('failedToSaveAccount', 'Failed to save account')),
        variant: 'destructive',
      });
    } finally {
      setIsLoading(false);
    }
  };

  const accountTypeOptions = accountService.getAccountTypeOptions();

  return (
    <Dialog open={isOpen} onOpenChange={handleClose}>
      <DialogContent className="sm:max-w-[600px]">
        <DialogHeader>
          <DialogTitle>
            {isEditing ? t('editAccount', 'Edit Account') : t('createNewAccount', 'Create New Account')}
          </DialogTitle>
        </DialogHeader>

        <form onSubmit={handleSubmit(onSubmit)} className="space-y-6">
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div className="space-y-2">
              <Label htmlFor="name">{t('accountName', 'Account Name')} *</Label>
              <Input
                id="name"
                placeholder={t("ui.account.namePlaceholder")}
                {...register('name')}
              />
              {errors.name && (
                <p className="text-sm text-destructive">{errors.name.message}</p>
              )}
            </div>

            <div className="space-y-2">
              <Label htmlFor="type">{t('accountType', 'Account Type')} *</Label>
              <Select 
                value={watch('type')?.toString() || "0"} 
                onValueChange={(value) => setValue('type', Number.parseInt(value) as AccountType)}
              >
                <SelectTrigger>
                  <SelectValue placeholder={t('selectAccountType', 'Select account type')} />
                </SelectTrigger>
                <SelectContent>
                  {accountTypeOptions.map((option) => (
                    <SelectItem key={option.value} value={option.value.toString()}>
                      <div className="flex items-center gap-2">
                        <span>{t(`accountTypes.${accountTypeKey(option.value)}`)}</span>
                      </div>
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              {errors.type && (
                <p className="text-sm text-destructive">{errors.type.message}</p>
              )}
            </div>

            <div className="space-y-2">
              <Label htmlFor="balance">{t('accountBalance', 'Balance')} *</Label>
              <Input
                id="balance"
                type="number"
                step="0.01"
                placeholder="0.00"
                {...register('balance', { valueAsNumber: true })}
              />
              <p className="text-xs text-muted-foreground">{t('onboarding.account.balanceHint')}</p>
              {errors.balance && (
                <p className="text-sm text-destructive">{errors.balance.message}</p>
              )}
            </div>

            <div className="space-y-2">
              <Label htmlFor="currency">{t('accountCurrency', 'Currency')} *</Label>
              <CurrencySelect
                value={watch('currency') as CurrencyCode}
                onValueChange={(value) => setValue('currency', value)}
                showCommonOnly={true}
                disabled={!!account?.currencyLocked}
              />
              {account?.currencyLocked && (
                <p className="text-xs text-muted-foreground">{t('ux.currencyLocked')}</p>
              )}
              {errors.currency && (
                <p className="text-sm text-destructive">{errors.currency.message}</p>
              )}
            </div>


            <div className="space-y-2">
              <Label htmlFor="color">{t('accountColor', 'Account Color')}</Label>
              <div className="flex gap-2 items-center">
                <Input
                  id="color"
                  type="color"
                  className="w-16 h-10 p-1 rounded cursor-pointer"
                  {...register('color')}
                />
                <Input
                  type="text"
                  className="flex-1"
                  value={watchedColor}
                  onChange={(e) => setValue('color', e.target.value)}
                  placeholder="#6366f1"
                />
              </div>
              {errors.color && (
                <p className="text-sm text-destructive">{errors.color.message}</p>
              )}
            </div>
          </div>

          <div className="space-y-2">
            <Label htmlFor="description">{t('accountDescription', 'Description')}</Label>
            <Textarea
              id="description"
              placeholder={t('optionalAccountDescription', 'Optional description for this account')}
              className="resize-none"
              rows={3}
              {...register('description')}
            />
            {errors.description && (
              <p className="text-sm text-destructive">{errors.description.message}</p>
            )}
          </div>

          <div className="flex items-center gap-2">
            <input
              id="isDefault"
              type="checkbox"
              className="rounded"
              {...register('isDefault')}
            />
            <Label htmlFor="isDefault">{t('setAsDefault', 'Set as default account')}</Label>
          </div>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              onClick={handleClose}
            >
              {t('cancel', 'Cancel')}
            </Button>
            <Button
              type="submit"
              disabled={isLoading}
            >
              {isLoading ? t('saving', 'Saving...') : (isEditing ? t('updateAccount', 'Update Account') : t('createAccount', 'Create Account'))}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
};