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
  Input,
  Label,
  Textarea
} from '../ui';
import { ArrowRight, AlertCircle } from 'lucide-react';
import { formatCurrency } from '../../lib/formatters';
import { CurrencyCode } from "@/types/currency";
import { toLocalISOString, getTodayInUserTimezone } from '../../lib/dateUtils';
import transferService, { TransferRequest } from '../../services/api/transferService';
import currencyService from '../../services/api/currencyService';
import accountService from '../../services/api/accountService';
import { useToast } from '../ui';
import { getErrorMessage } from "@/lib/errors";
import { useLatestCallback } from '@/hooks/useLatestCallback';

interface TransferModalProps {
  isOpen: boolean;
  onClose: () => void;
  sourceAccount: Account | null;
  onSuccess?: () => void;
}

export const TransferModal: React.FC<TransferModalProps> = ({
  isOpen,
  onClose,
  sourceAccount,
  onSuccess
}) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const [availableAccounts, setAvailableAccounts] = useState<Account[]>([]);
  const [selectedAccountId, setSelectedAccountId] = useState<string>('');
  const [description, setDescription] = useState('');
  const [amount, setAmount] = useState<string>('');
  
  // Exchange rate/amount mode state
  const [exchangeRate, setExchangeRate] = useState<string>('');
  const [convertedAmount, setConvertedAmount] = useState<string>('');
  const [rateMode, setRateMode] = useState<'rate' | 'amount'>('rate'); // 'rate' or 'amount'
  
  const [isSubmitting, setIsSubmitting] = useState(false);
  /** 1: pick where the money goes; 2: how much (and the rate, across currencies). */
  const [step, setStep] = useState<1 | 2>(1);
  const [isLoadingAccounts, setIsLoadingAccounts] = useState(false);

  // Load available accounts when modal opens
  const onOpen = useLatestCallback(() => {
    if (isOpen && sourceAccount) {
      void loadAvailableAccounts();
    }
  });
  useEffect(() => { onOpen(); }, [isOpen, sourceAccount, onOpen]);

  // Fetch exchange rate from API when currencies change
  const onAccountsChanged = useLatestCallback(() => {
    const selectedAccount = availableAccounts.find(acc => acc.id.toString() === selectedAccountId);
    if (sourceAccount && selectedAccount) {
      if (sourceAccount.currency !== selectedAccount.currency) {
        // Different currencies - fetch real rate from API
        void fetchExchangeRateForDefault(sourceAccount.currency, selectedAccount.currency);
      } else {
        // Same currency - set 1:1 rate
        setExchangeRate('1.0');
      }
    } else {
      setExchangeRate('');
    }
  });
  useEffect(() => { onAccountsChanged(); }, [selectedAccountId, sourceAccount, availableAccounts, onAccountsChanged]);

  const fetchExchangeRateForDefault = async (fromCurrency: string, toCurrency: string) => {
    try {
      const rateData = await currencyService.getExchangeRate(fromCurrency, toCurrency);
      if (rateData.isAvailable && rateData.rate) {
        setExchangeRate(rateData.rate.toFixed(4));
        updateCalculatedValues(amount, rateData.rate.toFixed(4), '');
      } else {
        // Fallback to 1.0 if API rate not available
        setExchangeRate('1.0');
        updateCalculatedValues(amount, '1.0', '');
      }
    } catch (error) {
      console.error('Error fetching default exchange rate:', error);
      // Fallback to 1.0 if API fails
      setExchangeRate('1.0');
      updateCalculatedValues(amount, '1.0', '');
    }
  };

  // Update calculated values based on current mode
  const updateCalculatedValues = (transferAmount: string, rate: string, convAmount: string) => {
    const amountNum = Number.parseFloat(transferAmount) || 0;
    const rateNum = Number.parseFloat(rate) || 0;
    const convAmountNum = Number.parseFloat(convAmount) || 0;

    if (rateMode === 'rate' && amountNum > 0 && rateNum > 0) {
      // Calculate converted amount from rate
      setConvertedAmount((amountNum * rateNum).toFixed(2));
    } else if (rateMode === 'amount' && amountNum > 0 && convAmountNum > 0) {
      // Calculate rate from converted amount
      const calculatedRate = convAmountNum / amountNum;
      setExchangeRate(calculatedRate.toFixed(4));
    }
  };

  // Handle rate input changes
  const handleRateChange = (value: string) => {
    setExchangeRate(value);
    updateCalculatedValues(amount, value, convertedAmount);
  };

  // Handle converted amount input changes
  const handleConvertedAmountChange = (value: string) => {
    setConvertedAmount(value);
    updateCalculatedValues(amount, exchangeRate, value);
  };

  // Handle transfer amount changes
  const handleAmountChange = (value: string) => {
    setAmount(value);
    updateCalculatedValues(value, exchangeRate, convertedAmount);
  };

  const loadAvailableAccounts = async () => {
    if (!sourceAccount) return;
    
    setIsLoadingAccounts(true);
    try {
      // Use existing accountService instead of duplicate API call
      const allAccounts = await accountService.getAccounts();
      // Filter out the source account and inactive accounts
      const availableAccounts = allAccounts.filter(acc => 
        acc.id !== sourceAccount.id && acc.isActive
      );
      setAvailableAccounts(availableAccounts);
    } catch (error: unknown) {
      console.error('Error loading available accounts:', error);
      toast({
        title: t('error', 'Error'),
        description: t('failedToLoadAccounts', 'Failed to load available accounts'),
        variant: "destructive",
      });
    } finally {
      setIsLoadingAccounts(false);
    }
  };


  const handleSubmit = async () => {
    if (!sourceAccount || !selectedAccountId || !amount) return;

    const transferAmount = Number.parseFloat(amount);
    if (Number.isNaN(transferAmount) || transferAmount <= 0) {
      toast({
        title: t('error', 'Error'),
        description: t('pleaseEnterValidAmount', 'Please enter a valid amount'),
        variant: "destructive",
      });
      return;
    }

    if (transferAmount > sourceAccount.balance) {
      toast({
        title: t('error', 'Error'),
        description: t('insufficientBalance', 'Insufficient balance for this transfer'),
        variant: "destructive",
      });
      return;
    }

    // Check if exchange rate is required for cross-currency transfer
    const selectedAccount = availableAccounts.find(acc => acc.id.toString() === selectedAccountId);
    const requiresConversion = sourceAccount.currency !== selectedAccount?.currency;
    
    if (requiresConversion && (!exchangeRate || Number.isNaN(Number.parseFloat(exchangeRate)))) {
      toast({
        title: t('error', 'Error'),
        description: t('exchangeRateRequired', 'Exchange rate is required for cross-currency transfers. Please enter a valid rate.'),
        variant: "destructive",
      });
      return;
    }

    setIsSubmitting(true);
    try {
      // Determine final exchange rate
      let finalExchangeRate: number | undefined;
      if (requiresConversion) {
        finalExchangeRate = Number.parseFloat(exchangeRate);
        if (Number.isNaN(finalExchangeRate)) {
          throw new Error('Invalid exchange rate');
        }
      }

      // Create transfer request
      const request: TransferRequest = {
        fromAccountId: sourceAccount.id,
        toAccountId: Number.parseInt(selectedAccountId),
        amount: transferAmount,
        customExchangeRate: finalExchangeRate,
        description: description || undefined,
        transferType: "MoneyTransfer",
        transferDate: toLocalISOString(getTodayInUserTimezone())
      };

      await transferService.executeTransfer(request);
      
      toast({
        variant: "success",
        title: t('transferCompleted', 'Transfer completed successfully'),
      });

      onSuccess?.();
      handleClose();
    } catch (error: unknown) {
      console.error('Error executing transfer:', error);
      toast({
        title: t('error', 'Error'),
        description: getErrorMessage(error, t('transferFailed', 'Transfer failed')),
        variant: "destructive",
      });
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleClose = () => {
    setSelectedAccountId('');
    setDescription('');
    setAmount('');
    setExchangeRate('');
    setConvertedAmount('');
    setRateMode('rate');
    setStep(1);
    onClose();
  };


  if (!sourceAccount) return null;
  const selectedDestination = availableAccounts.find((acc) => acc.id.toString() === selectedAccountId);

  return (
    <Dialog open={isOpen} onOpenChange={handleClose}>
      <DialogContent className="sm:max-w-2xl">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <ArrowRight className="w-5 h-5" />
            {t('transferFunds', 'Transfer Funds')}
          </DialogTitle>
          <DialogDescription>
            {step === 1 ? t('ux.transferStep1') : t('ux.transferStep2')}
          </DialogDescription>
        </DialogHeader>

        {/* Step indicator */}
        <div className="flex gap-1.5" aria-hidden>
          <span className="h-1 flex-1 rounded-full bg-primary" />
          <span className={`h-1 flex-1 rounded-full ${step === 2 ? 'bg-primary' : 'bg-muted'}`} />
        </div>

        {/* From → To, always visible so the user knows which way the money goes */}
        <div className="flex items-center gap-2 rounded-lg border border-border bg-muted/40 p-3 text-sm">
          <div className="min-w-0 flex-1">
            <p className="text-xs text-muted-foreground">{t('fromAccount', 'From Account')}</p>
            <p className="truncate font-medium">{sourceAccount.name}</p>
            <p className="text-xs tabular-nums text-muted-foreground">
              {formatCurrency(sourceAccount.balance, sourceAccount.currency as CurrencyCode)}
            </p>
          </div>
          <ArrowRight className="h-4 w-4 shrink-0 text-muted-foreground" aria-hidden />
          <div className="min-w-0 flex-1 text-right">
            <p className="text-xs text-muted-foreground">{t('toAccount', 'To Account')}</p>
            <p className="truncate font-medium">{selectedDestination?.name ?? '—'}</p>
            {selectedDestination && (
              <p className="text-xs tabular-nums text-muted-foreground">
                {formatCurrency(selectedDestination.balance, selectedDestination.currency as CurrencyCode)}
              </p>
            )}
          </div>
        </div>

        {step === 1 ? (
          <div role="radiogroup" aria-label={t('toAccount', 'To Account')} className="space-y-2">
            {isLoadingAccounts && <p className="text-sm text-muted-foreground">{t('loading', 'Loading...')}</p>}
            {!isLoadingAccounts && availableAccounts.length === 0 && (
              <p className="text-sm text-muted-foreground">{t('ux.transferNoOtherAccounts')}</p>
            )}
            {availableAccounts.map((account) => {
              const selected = selectedAccountId === account.id.toString();
              return (
                <button
                  key={account.id}
                  type="button"
                  role="radio"
                  aria-checked={selected}
                  onClick={() => {
                    setSelectedAccountId(account.id.toString());
                    setStep(2);
                  }}
                  className={`flex min-h-12 w-full items-center justify-between gap-3 rounded-lg border px-4 py-3 text-left transition-colors hover:bg-muted/60 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring ${
                    selected ? 'border-primary bg-primary/5' : 'border-border'
                  }`}
                >
                  <span className="min-w-0">
                    <span className="block truncate font-medium">{account.name}</span>
                    <span className="text-xs text-muted-foreground">{account.currency}</span>
                  </span>
                  <span className="shrink-0 text-sm tabular-nums text-muted-foreground">
                    {formatCurrency(account.balance, account.currency as CurrencyCode)}
                  </span>
                </button>
              );
            })}
          </div>
        ) : (
        <div className="space-y-6">
          {/* Transfer Amount */}
          <div className="space-y-3">
            <div className="space-y-2">
              <Label htmlFor="transferAmount" className="text-sm font-medium">
                {t('transferAmount', 'Transfer Amount')} *
              </Label>
              <Input
                id="transferAmount"
                type="number"
                step="0.01"
                min="0.01"
                max={sourceAccount?.balance}
                value={amount}
                onChange={(e) => handleAmountChange(e.target.value)}
                placeholder={t('enterAmount', 'Enter amount')}
              />
              {sourceAccount && (
                <div className="text-xs text-muted-foreground">
                  {t('availableBalance', 'Available balance')}: {formatCurrency(sourceAccount.balance, sourceAccount.currency as CurrencyCode)}
                </div>
              )}
            </div>
          </div>

          {/* Exchange Rate/Amount Selection for cross-currency transfers */}
          {(() => {
            const selectedAccount = availableAccounts.find(acc => acc.id.toString() === selectedAccountId);
            const requiresConversion = sourceAccount && selectedAccount && sourceAccount.currency !== selectedAccount.currency;
            
            if (!requiresConversion) return null;
            
            return (
              <div className="space-y-4 p-4 border border-primary/30 bg-primary/10 rounded-lg">
                <div className="flex items-center gap-4">
                  <h4 className="font-medium text-sm">{t('ux.currencyConversion')}</h4>
                  <div className="flex items-center gap-2">
                    <label className="flex items-center gap-1 text-xs">
                      <input
                        type="radio"
                        name="rateMode"
                        checked={rateMode === 'rate'}
                        onChange={() => setRateMode('rate')}
                        className="text-xs"
                      />
                      {t("ui.transfer.setRate")}
                    </label>
                    <label className="flex items-center gap-1 text-xs">
                      <input
                        type="radio"
                        name="rateMode"
                        checked={rateMode === 'amount'}
                        onChange={() => setRateMode('amount')}
                        className="text-xs"
                      />
                      {t("ui.transfer.setAmount")}
                    </label>
                  </div>
                </div>

                <div className="grid grid-cols-2 gap-4">
                  {/* Exchange Rate Input */}
                  <div className="space-y-2">
                    <Label htmlFor="exchangeRate" className="text-sm">
                      {t("ui.transfer.exchangeRate")}
                      <span className="text-muted-foreground ml-1 text-xs">
                        (1 {sourceAccount.currency} = ? {selectedAccount.currency})
                      </span>
                    </Label>
                    <Input
                      id="exchangeRate"
                      type="number"
                      step="0.0001"
                      min="0.0001"
                      value={exchangeRate}
                      onChange={(e) => handleRateChange(e.target.value)}
                      placeholder={t("ui.transaction.rate")}
                      disabled={rateMode === 'amount'}
                      className={rateMode === 'amount' ? 'bg-muted' : ''}
                    />
                  </div>

                  {/* Converted Amount Input */}
                  <div className="space-y-2">
                    <Label htmlFor="convertedAmount" className="text-sm">
                      {t("ui.transfer.recipientReceives")}
                      <span className="text-muted-foreground ml-1 text-xs">
                        ({selectedAccount.currency})
                      </span>
                    </Label>
                    <Input
                      id="convertedAmount"
                      type="number"
                      step="0.01"
                      min="0.01"
                      value={convertedAmount}
                      onChange={(e) => handleConvertedAmountChange(e.target.value)}
                      placeholder={t("ui.transaction.amount")}
                      disabled={rateMode === 'rate'}
                      className={rateMode === 'rate' ? 'bg-muted' : ''}
                    />
                  </div>
                </div>

                {/* Quick preview */}
                {amount && Number.parseFloat(amount) > 0 && (
                  <div className="text-xs text-muted-foreground bg-card p-2 rounded border">
                    {formatCurrency(Number.parseFloat(amount), sourceAccount.currency as CurrencyCode)} <ArrowRight className="inline h-3 w-3 mx-1 align-[-2px]" aria-hidden="true" /> {formatCurrency(Number.parseFloat(convertedAmount) || 0, selectedAccount.currency as CurrencyCode)}
                    {exchangeRate && Number.parseFloat(exchangeRate) > 0 && (
                      <span className="ml-2 opacity-75">
                        ({t('rate')}: 1 {sourceAccount.currency} = {Number.parseFloat(exchangeRate).toFixed(4)} {selectedAccount.currency})
                      </span>
                    )}
                  </div>
                )}
              </div>
            );
          })()}

          {/* Balance Preview */}
          {amount && Number.parseFloat(amount) > 0 && (
            <div className="p-3 border border-border bg-muted rounded-lg">
              <div className="space-y-2 text-sm">
                <div className="flex justify-between">
                  <span>{t('currentBalance', 'Current balance')}:</span>
                  <span className="font-medium">
                    {formatCurrency(sourceAccount?.balance || 0, sourceAccount?.currency as CurrencyCode)}
                  </span>
                </div>
                
                <div className="flex justify-between">
                  <span>{t('afterTransfer', 'After transfer')}:</span>
                  <span className={`font-medium ${
                    (sourceAccount?.balance || 0) - Number.parseFloat(amount) >= 0 
                      ? 'text-success' 
                      : 'text-destructive'
                  }`}>
                    {formatCurrency((sourceAccount?.balance || 0) - Number.parseFloat(amount), sourceAccount?.currency as CurrencyCode)}
                  </span>
                </div>
                
                {(sourceAccount?.balance || 0) - Number.parseFloat(amount) < 0 && (
                  <div className="flex items-center gap-1 text-xs text-destructive">
                    <AlertCircle className="w-3 h-3" />
                    <span>{t('insufficientFunds', 'Insufficient funds for this transfer')}</span>
                  </div>
                )}
              </div>
            </div>
          )}

          {/* Description */}
          <div className="space-y-2">
            <Label htmlFor="description">{t('description', 'Description')} ({t('optional', 'Optional')})</Label>
            <Textarea
              id="description"
              placeholder={t('transferDescription', 'Add a note about this transfer...')}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              rows={2}
            />
          </div>
        </div>
        )}

        <DialogFooter>
          {step === 1 ? (
            <>
              <Button variant="outline" onClick={handleClose}>
                {t('cancel', 'Cancel')}
              </Button>
              <Button onClick={() => setStep(2)} disabled={!selectedAccountId}>
                {t('ux.next')}
              </Button>
            </>
          ) : (
            <>
              <Button variant="outline" onClick={() => setStep(1)} disabled={isSubmitting}>
                {t('ux.back')}
              </Button>
              <Button
                onClick={handleSubmit}
                disabled={!selectedAccountId || !amount || isSubmitting || Number.parseFloat(amount || '0') <= 0}
              >
                {isSubmitting ? t('transferring', 'Transferring...') : t('executeTransfer', 'Execute Transfer')}
              </Button>
            </>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};