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
  Textarea
} from '../ui';
import { ArrowRight, AlertCircle } from 'lucide-react';
import { formatCurrency } from '../../lib/formatters';
import { toLocalISOString, getTodayInUserTimezone } from '../../lib/dateUtils';
import transferService, { TransferRequest } from '../../services/api/transferService';
import currencyService from '../../services/api/currencyService';
import accountService from '../../services/api/accountService';
import { useToast } from '../ui';
import { asApiError } from "@/lib/utils";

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
  const [isLoadingAccounts, setIsLoadingAccounts] = useState(false);

  // Load available accounts when modal opens
  useEffect(() => {
    if (isOpen && sourceAccount) {
      loadAvailableAccounts();
    }
  }, [isOpen, sourceAccount]);

  // Fetch exchange rate from API when currencies change
  useEffect(() => {
    const selectedAccount = availableAccounts.find(acc => acc.id.toString() === selectedAccountId);
    if (sourceAccount && selectedAccount) {
      if (sourceAccount.currency !== selectedAccount.currency) {
        // Different currencies - fetch real rate from API
        fetchExchangeRateForDefault(sourceAccount.currency, selectedAccount.currency);
      } else {
        // Same currency - set 1:1 rate
        setExchangeRate('1.0');
      }
    } else {
      setExchangeRate('');
    }
  }, [selectedAccountId, sourceAccount, availableAccounts]);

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
    const amountNum = parseFloat(transferAmount) || 0;
    const rateNum = parseFloat(rate) || 0;
    const convAmountNum = parseFloat(convAmount) || 0;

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
    } catch (caught) {
      const error = asApiError(caught);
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

    const transferAmount = parseFloat(amount);
    if (isNaN(transferAmount) || transferAmount <= 0) {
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
    
    if (requiresConversion && (!exchangeRate || isNaN(parseFloat(exchangeRate)))) {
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
        finalExchangeRate = parseFloat(exchangeRate);
        if (isNaN(finalExchangeRate)) {
          throw new Error('Invalid exchange rate');
        }
      }

      // Create transfer request
      const request: TransferRequest = {
        fromAccountId: sourceAccount.id,
        toAccountId: parseInt(selectedAccountId),
        amount: transferAmount,
        customExchangeRate: finalExchangeRate,
        description: description || undefined,
        transferType: "MoneyTransfer",
        transferDate: toLocalISOString(getTodayInUserTimezone())
      };

      const result = await transferService.executeTransfer(request);
      
      toast({
        title: t('success', 'Success'),
        description: result.message || t('transferCompleted', 'Transfer completed successfully'),
      });

      onSuccess?.();
      handleClose();
    } catch (caught) {
      const error = asApiError(caught);
      console.error('Error executing transfer:', error);
      toast({
        title: t('error', 'Error'),
        description: error.message || t('transferFailed', 'Transfer failed'),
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
    onClose();
  };


  if (!sourceAccount) return null;

  return (
    <Dialog open={isOpen} onOpenChange={handleClose}>
      <DialogContent className="sm:max-w-2xl max-h-[90vh] overflow-y-auto">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <ArrowRight className="w-5 h-5" />
            {t('transferFunds', 'Transfer Funds')}
          </DialogTitle>
          <DialogDescription>
            {t('transferDescription', 'Transfer transactions and balance from one account to another with automatic currency conversion')}
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-6">
          {/* Source Account Info */}
          <div className="p-4 border border-blue-200 bg-blue-50 dark:bg-blue-950/20 dark:border-blue-800 rounded-lg">
            <h4 className="font-medium mb-2">{t('fromAccount', 'From Account')}</h4>
            <div className="flex items-center justify-between">
              <span className="font-medium">{sourceAccount.name}</span>
              <span className="text-sm text-muted-foreground">
                {formatCurrency(sourceAccount.balance, sourceAccount.currency as any)}
              </span>
            </div>
          </div>

          {/* Destination Account Selection */}
          <div className="space-y-2">
            <Label htmlFor="toAccount">{t('toAccount', 'To Account')} *</Label>
            <Select value={selectedAccountId} onValueChange={setSelectedAccountId}>
              <SelectTrigger>
                <SelectValue 
                  placeholder={isLoadingAccounts ? t('loading', 'Loading...') : t('selectAccount', 'Select an account')} 
                />
              </SelectTrigger>
              <SelectContent>
                {availableAccounts.map((account) => (
                  <SelectItem key={account.id} value={account.id.toString()}>
                    <div className="flex items-center justify-between w-full">
                      <span>{account.name}</span>
                      <span className="text-sm text-muted-foreground ml-2">
                        {formatCurrency(account.balance, account.currency as any)}
                      </span>
                    </div>
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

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
                  {t('availableBalance', 'Available balance')}: {formatCurrency(sourceAccount.balance, sourceAccount.currency as any)}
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
              <div className="space-y-4 p-4 border border-blue-200 bg-blue-50 dark:bg-blue-950/20 dark:border-blue-800 rounded-lg">
                <div className="flex items-center gap-4">
                  <h4 className="font-medium text-sm">Currency Conversion:</h4>
                  <div className="flex items-center gap-2">
                    <label className="flex items-center gap-1 text-xs">
                      <input
                        type="radio"
                        name="rateMode"
                        checked={rateMode === 'rate'}
                        onChange={() => setRateMode('rate')}
                        className="text-xs"
                      />
                      Set Rate
                    </label>
                    <label className="flex items-center gap-1 text-xs">
                      <input
                        type="radio"
                        name="rateMode"
                        checked={rateMode === 'amount'}
                        onChange={() => setRateMode('amount')}
                        className="text-xs"
                      />
                      Set Amount
                    </label>
                  </div>
                </div>

                <div className="grid grid-cols-2 gap-4">
                  {/* Exchange Rate Input */}
                  <div className="space-y-2">
                    <Label htmlFor="exchangeRate" className="text-sm">
                      Exchange Rate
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
                      placeholder="Rate"
                      disabled={rateMode === 'amount'}
                      className={rateMode === 'amount' ? 'bg-gray-100 dark:bg-gray-800' : ''}
                    />
                  </div>

                  {/* Converted Amount Input */}
                  <div className="space-y-2">
                    <Label htmlFor="convertedAmount" className="text-sm">
                      Recipient Receives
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
                      placeholder="Amount"
                      disabled={rateMode === 'rate'}
                      className={rateMode === 'rate' ? 'bg-gray-100 dark:bg-gray-800' : ''}
                    />
                  </div>
                </div>

                {/* Quick preview */}
                {amount && parseFloat(amount) > 0 && (
                  <div className="text-xs text-muted-foreground bg-white dark:bg-gray-900 p-2 rounded border">
                    {formatCurrency(parseFloat(amount), sourceAccount.currency as any)} → {formatCurrency(parseFloat(convertedAmount) || 0, selectedAccount.currency as any)}
                    {exchangeRate && parseFloat(exchangeRate) > 0 && (
                      <span className="ml-2 opacity-75">
                        (Rate: 1 {sourceAccount.currency} = {parseFloat(exchangeRate).toFixed(4)} {selectedAccount.currency})
                      </span>
                    )}
                  </div>
                )}
              </div>
            );
          })()}

          {/* Balance Preview */}
          {amount && parseFloat(amount) > 0 && (
            <div className="p-3 border border-gray-200 bg-gray-50 dark:bg-gray-900 dark:border-gray-700 rounded-lg">
              <div className="space-y-2 text-sm">
                <div className="flex justify-between">
                  <span>{t('currentBalance', 'Current balance')}:</span>
                  <span className="font-medium">
                    {formatCurrency(sourceAccount?.balance || 0, sourceAccount?.currency as any)}
                  </span>
                </div>
                
                <div className="flex justify-between">
                  <span>{t('afterTransfer', 'After transfer')}:</span>
                  <span className={`font-medium ${
                    (sourceAccount?.balance || 0) - parseFloat(amount) >= 0 
                      ? 'text-green-700 dark:text-green-300' 
                      : 'text-red-700 dark:text-red-300'
                  }`}>
                    {formatCurrency((sourceAccount?.balance || 0) - parseFloat(amount), sourceAccount?.currency as any)}
                  </span>
                </div>
                
                {(sourceAccount?.balance || 0) - parseFloat(amount) < 0 && (
                  <div className="flex items-center gap-1 text-xs text-red-700 dark:text-red-300">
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

        <DialogFooter>
          <Button variant="outline" onClick={handleClose}>
            {t('cancel', 'Cancel')}
          </Button>
          <Button 
            onClick={handleSubmit}
            disabled={!selectedAccountId || !amount || isSubmitting || parseFloat(amount || '0') <= 0}
          >
            {isSubmitting ? t('transferring', 'Transferring...') : t('executeTransfer', 'Execute Transfer')}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
};