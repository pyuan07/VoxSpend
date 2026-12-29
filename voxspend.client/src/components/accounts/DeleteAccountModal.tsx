import React, { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { Account } from '../../types';
import { 
  Dialog, 
  DialogContent, 
  DialogHeader, 
  DialogTitle, 
  DialogDescription,
  DialogFooter,
  Button,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Input,
  Label,
} from '../ui';
import { AlertTriangle, RefreshCw, Info } from 'lucide-react';
import { formatCurrency } from '../../lib/formatters';
import { CurrencyCode } from "@/types/currency";
import { useAccountStore } from '../../stores/accountStore';
import currencyService from '../../services/api/currencyService';
import { useToast } from '../ui';

interface DeleteAccountModalProps {
  isOpen: boolean;
  onClose: () => void;
  account: Account | null;
  onConfirm: (accountId: number, transferToAccountId: number, customExchangeRate?: number) => Promise<void>;
}

export const DeleteAccountModal: React.FC<DeleteAccountModalProps> = ({
  isOpen,
  onClose,
  account,
  onConfirm
}) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const { accounts } = useAccountStore();
  const [selectedTransferAccountId, setSelectedTransferAccountId] = useState<string>('');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [exchangeRate, setExchangeRate] = useState<number | null>(null);
  const [customRate, setCustomRate] = useState<string>('');
  const [useCustomRate, setUseCustomRate] = useState(false);
  const [convertedBalance, setConvertedBalance] = useState<number | null>(null);
  const [isLoadingRate, setIsLoadingRate] = useState(false);

  // Filter out the account being deleted and get available accounts for transfer
  const availableAccounts = accounts.filter(acc => 
    acc.id !== account?.id && acc.isActive
  );

  // Get selected target account
  const targetAccount = availableAccounts.find(a => a.id.toString() === selectedTransferAccountId);
  const needsConversion = targetAccount && account && account.currency !== targetAccount.currency;

  // Fetch exchange rate when target account changes
  useEffect(() => {
    const fetchExchangeRate = async () => {
      if (!needsConversion || !account || !targetAccount) {
        setExchangeRate(null);
        setConvertedBalance(null);
        return;
      }

      setIsLoadingRate(true);
      try {
        const rateResponse = await currencyService.getExchangeRate(account.currency, targetAccount.currency);
        if (rateResponse.isAvailable && rateResponse.rate) {
          setExchangeRate(rateResponse.rate);
          setConvertedBalance(account.balance * rateResponse.rate);
        } else {
          setExchangeRate(null);
          setConvertedBalance(null);
        }
      } catch (error) {
        console.error('Error fetching exchange rate:', error);
        setExchangeRate(null);
        setConvertedBalance(null);
      } finally {
        setIsLoadingRate(false);
      }
    };

    void fetchExchangeRate();
  }, [selectedTransferAccountId, account, targetAccount, needsConversion]);

  // Update converted balance when custom rate changes
  useEffect(() => {
    if (useCustomRate && customRate && account) {
      const rate = Number.parseFloat(customRate);
      if (!Number.isNaN(rate)) {
        setConvertedBalance(account.balance * rate);
      }
    } else if (exchangeRate && account) {
      setConvertedBalance(account.balance * exchangeRate);
    }
  }, [useCustomRate, customRate, exchangeRate, account]);

  const handleSubmit = async () => {
    if (!account || !selectedTransferAccountId) return;

    try {
      setIsSubmitting(true);
      const finalRate = useCustomRate && customRate ? Number.parseFloat(customRate) : undefined;
      await onConfirm(account.id, Number.parseInt(selectedTransferAccountId), finalRate);
      onClose();
      setSelectedTransferAccountId('');
      setCustomRate('');
      setUseCustomRate(false);
      setExchangeRate(null);
      setConvertedBalance(null);
    } catch (error) {
      console.error('Error deleting account:', error);
    } finally {
      setIsSubmitting(false);
    }
  };

  const refreshExchangeRates = async () => {
    try {
      const updateResult = await currencyService.updateExchangeRates();
      if (updateResult.updated) {
        toast({
          variant: "success",
          title: t('exchangeRatesUpdated', 'Exchange rates updated successfully'),
        });
        // Refresh the current rate
        if (needsConversion && account && targetAccount) {
          const rateResponse = await currencyService.getExchangeRate(account.currency, targetAccount.currency);
          if (rateResponse.isAvailable && rateResponse.rate) {
            setExchangeRate(rateResponse.rate);
            if (!useCustomRate) {
              setConvertedBalance(account.balance * rateResponse.rate);
            }
          }
        }
      } else {
        toast({
          title: t('info', 'Info'),
          description: t('ratesAlreadyCurrent', 'Exchange rates are already current'),
        });
      }
    } catch (error: unknown) {
      console.error('Error updating exchange rates:', error);
      toast({
        title: t('warning', 'Warning'),
        description: t('ratesUpdateLimited', 'Rate updates are limited. Background service updates rates automatically every 24 hours.'),
        variant: "destructive",
      });
    }
  };

  const handleClose = () => {
    setSelectedTransferAccountId('');
    setCustomRate('');
    setUseCustomRate(false);
    setExchangeRate(null);
    setConvertedBalance(null);
    onClose();
  };

  if (!account) return null;

  return (
    <Dialog open={isOpen} onOpenChange={handleClose}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <AlertTriangle className="w-5 h-5 text-destructive" />
            {t('deleteAccount', 'Delete Account')}
          </DialogTitle>
          <DialogDescription>
            {t('deleteAccountDescription', 'This action cannot be undone. This will permanently delete the account and transfer all transactions to another account.')}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-4">
          <div className="p-4 border border-warning-surface/40 bg-warning-surface/15 rounded-lg">
            <div className="flex items-start gap-3">
              <AlertTriangle className="h-5 w-5 text-warning mt-0.5 flex-shrink-0" />
              <div className="space-y-2">
                <p><strong>{t('accountToDelete', 'Account to delete')}:</strong> {account.name}</p>
                <p><strong>{t('currentBalance', 'Current balance')}:</strong> {formatCurrency(account.balance, account.currency as CurrencyCode)}</p>
                <p className="text-sm text-muted-foreground">
                  {t('transferWarning', 'All transactions and the account balance will be transferred to the selected account.')}
                </p>
              </div>
            </div>
          </div>

          {availableAccounts.length === 0 ? (
            <div className="p-4 border border-destructive/30 bg-destructive/10 rounded-lg">
              <div className="flex items-start gap-3">
                <AlertTriangle className="h-5 w-5 text-destructive flex-shrink-0" />
                <div>
                  {t('noAccountsAvailable', 'No other accounts available for transfer. You must have at least one other active account to delete this one.')}
                </div>
              </div>
            </div>
          ) : (
            <div className="space-y-4">
              <div className="space-y-2">
                <label htmlFor="transfer-target-account" className="text-sm font-medium">
                  {t('transferToAccount', 'Transfer all transactions and balance to:')}
                </label>
                <Select value={selectedTransferAccountId} onValueChange={setSelectedTransferAccountId}>
                  <SelectTrigger id="transfer-target-account" aria-required>
                    <SelectValue placeholder={t('selectAccount', 'Select an account')} />
                  </SelectTrigger>
                  <SelectContent>
                    {availableAccounts.map((acc) => (
                      <SelectItem key={acc.id} value={acc.id.toString()}>
                        <div className="flex items-center justify-between w-full">
                          <span>{acc.name}</span>
                          <div className="flex items-center gap-2 ml-2">
                            <span className="text-xs text-muted-foreground">{acc.currency}</span>
                            <span className="text-sm text-muted-foreground">
                              {formatCurrency(acc.balance, acc.currency as CurrencyCode)}
                            </span>
                          </div>
                        </div>
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>

              {/* Currency Conversion Section */}
              {needsConversion && (
                <div className="p-4 border border-warning-surface/40 bg-warning-surface/15 rounded-lg">
                  <div className="flex items-start justify-between mb-3">
                    <h4 className="font-medium flex items-center gap-2">
                      <AlertTriangle className="w-4 h-4" />
                      {t('currencyConversion', 'Currency Conversion')}
                    </h4>
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={refreshExchangeRates}
                      className="flex items-center gap-1"
                    >
                      <RefreshCw className="w-3 h-3" />
                      {t('refresh', 'Refresh')}
                    </Button>
                  </div>
                  
                  <div className="space-y-3">
                    {isLoadingRate ? (
                      <div className="text-sm text-muted-foreground">
                        {t('loadingExchangeRate', 'Loading exchange rate...')}
                      </div>
                    ) : exchangeRate ? (
                      <>
                        <div className="flex items-center justify-between text-sm">
                          <span>{t('currentRate', 'Current Rate')}:</span>
                          <span className="font-medium">
                            1 {account.currency} = {exchangeRate.toFixed(6)} {targetAccount.currency}
                          </span>
                        </div>
                        
                        <div className="flex items-center gap-2">
                          <input
                            type="checkbox"
                            id="useCustomRate"
                            checked={useCustomRate}
                            onChange={(e) => setUseCustomRate(e.target.checked)}
                            className="rounded"
                          />
                          <Label htmlFor="useCustomRate" className="text-sm">
                            {t('useCustomRate', 'Use custom exchange rate')}
                          </Label>
                        </div>

                        {useCustomRate && (
                          <div className="space-y-1">
                            <Label htmlFor="customRate" className="text-sm">
                              {t('customRate', 'Custom Rate')} (1 {account.currency} = ? {targetAccount.currency})
                            </Label>
                            <Input
                              id="customRate"
                              type="number"
                              step="0.000001"
                              value={customRate}
                              onChange={(e) => setCustomRate(e.target.value)}
                              placeholder={exchangeRate.toString()}
                            />
                          </div>
                        )}
                      </>
                    ) : (
                      <div className="text-sm text-warning">
                        {t('exchangeRateNotAvailable', 'Exchange rate not available. Manual rate entry required.')}
                      </div>
                    )}
                  </div>
                </div>
              )}

              {/* Balance Conversion Preview */}
              {needsConversion && convertedBalance !== null && (
                <div className="p-4 border border-success/30 bg-success/10 rounded-lg">
                  <h4 className="font-medium mb-3 flex items-center gap-2">
                    <Info className="w-4 h-4" />
                    {t('conversionPreview', 'Conversion Preview')}
                  </h4>
                  
                  <div className="space-y-2 text-sm">
                    <div className="flex justify-between">
                      <span>{t('originalBalance', 'Original balance')}:</span>
                      <span className="font-medium">
                        {formatCurrency(account.balance, account.currency as CurrencyCode)}
                      </span>
                    </div>
                    
                    <div className="flex justify-between">
                      <span>{t('convertedBalance', 'Converted balance')}:</span>
                      <span className="font-medium">
                        {formatCurrency(convertedBalance, targetAccount.currency as CurrencyCode)}
                      </span>
                    </div>

                    <div className="flex justify-between text-xs text-muted-foreground">
                      <span>{t('usingRate', 'Using rate')}:</span>
                      <span>
                        {useCustomRate && customRate 
                          ? Number.parseFloat(customRate).toFixed(6)
                          : exchangeRate?.toFixed(6) || 'N/A'
                        }
                      </span>
                    </div>
                  </div>
                </div>
              )}
            </div>
          )}
        </div>

        <DialogFooter>
          <Button variant="outline" onClick={handleClose}>
            {t('cancel', 'Cancel')}
          </Button>
          <Button 
            variant="destructive" 
            onClick={handleSubmit}
            disabled={!selectedTransferAccountId || isSubmitting || availableAccounts.length === 0}
          >
            {isSubmitting ? t('deleting', 'Deleting...') : t('deleteAccount', 'Delete Account')}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};