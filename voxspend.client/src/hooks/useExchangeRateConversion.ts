import { useCallback, useEffect, useRef, useState } from 'react';
import currencyService from '@/services/api/currencyService';

export type RateMode = 'rate' | 'amount';
export type ConversionDirection = 'multiply' | 'divide';

export function computeTargetAmount(
  primaryAmount: number,
  rate: number,
  direction: ConversionDirection
): string {
  if (primaryAmount <= 0 || rate <= 0) return '';
  const result = direction === 'multiply' ? primaryAmount * rate : primaryAmount / rate;
  return result.toFixed(2);
}

export function computeExchangeRate(
  primaryAmount: number,
  targetAmount: number,
  direction: ConversionDirection
): string {
  if (primaryAmount <= 0 || targetAmount <= 0) return '';
  const result = direction === 'multiply' ? targetAmount / primaryAmount : primaryAmount / targetAmount;
  return result.toFixed(4);
}

interface UseExchangeRateConversionOptions {
  fromCurrency?: string;
  toCurrency?: string;
  primaryAmount: string;
  direction: ConversionDirection;
  sameCurrencyRate?: string;
  fallbackRateOnUnavailable?: string;
}

export function useExchangeRateConversion({
  fromCurrency,
  toCurrency,
  primaryAmount,
  direction,
  sameCurrencyRate = '',
  fallbackRateOnUnavailable,
}: UseExchangeRateConversionOptions) {
  const [exchangeRate, setExchangeRate] = useState<string>('');
  const [targetAmount, setTargetAmount] = useState<string>('');
  const [rateMode, setRateMode] = useState<RateMode>('rate');

  const requestIdRef = useRef(0);
  const primaryAmountRef = useRef(primaryAmount);
  primaryAmountRef.current = primaryAmount;
  const rateModeRef = useRef(rateMode);
  rateModeRef.current = rateMode;

  const recalculate = useCallback(
    (nextPrimary: string, nextRate: string, nextTarget: string, mode: RateMode = rateModeRef.current) => {
      const amountNum = Number.parseFloat(nextPrimary) || 0;
      const rateNum = Number.parseFloat(nextRate) || 0;
      const targetNum = Number.parseFloat(nextTarget) || 0;

      if (mode === 'rate' && amountNum > 0 && rateNum > 0) {
        setTargetAmount(computeTargetAmount(amountNum, rateNum, direction));
      } else if (mode === 'amount' && amountNum > 0 && targetNum > 0) {
        setExchangeRate(computeExchangeRate(amountNum, targetNum, direction));
      }
    },
    [direction]
  );

  useEffect(() => {
    const requestId = ++requestIdRef.current;

    if (!fromCurrency || !toCurrency) {
      setExchangeRate('');
      setTargetAmount('');
      return;
    }

    if (fromCurrency === toCurrency) {
      setExchangeRate(sameCurrencyRate);
      setTargetAmount('');
      return;
    }

    const applyUnavailableFallback = () => {
      if (fallbackRateOnUnavailable !== undefined) {
        setExchangeRate(fallbackRateOnUnavailable);
        recalculate(primaryAmountRef.current, fallbackRateOnUnavailable, '');
      } else {
        setExchangeRate('');
        setTargetAmount('');
        setRateMode('amount');
      }
    };

    const fetchRate = async () => {
      try {
        const rateData = await currencyService.getExchangeRate(fromCurrency, toCurrency);
        if (requestIdRef.current !== requestId) return;

        if (rateData.isAvailable && rateData.rate) {
          const formatted = rateData.rate.toFixed(4);
          setExchangeRate(formatted);
          recalculate(primaryAmountRef.current, formatted, '');
        } else {
          applyUnavailableFallback();
        }
      } catch (error) {
        if (requestIdRef.current !== requestId) return;
        console.error('Error fetching exchange rate:', error);
        applyUnavailableFallback();
      }
    };

    void fetchRate();
  }, [fromCurrency, toCurrency, sameCurrencyRate, fallbackRateOnUnavailable, recalculate]);

  const handleRateChange = useCallback(
    (value: string) => {
      setExchangeRate(value);
      recalculate(primaryAmountRef.current, value, targetAmount);
    },
    [recalculate, targetAmount]
  );

  const handleTargetAmountChange = useCallback(
    (value: string) => {
      setTargetAmount(value);
      recalculate(primaryAmountRef.current, exchangeRate, value);
    },
    [recalculate, exchangeRate]
  );

  const syncWithPrimaryAmount = useCallback(
    (nextPrimary: string) => {
      if (exchangeRate && nextPrimary) {
        recalculate(nextPrimary, exchangeRate, targetAmount);
      }
    },
    [exchangeRate, targetAmount, recalculate]
  );

  return {
    exchangeRate,
    setExchangeRate,
    targetAmount,
    setTargetAmount,
    rateMode,
    setRateMode,
    handleRateChange,
    handleTargetAmountChange,
    syncWithPrimaryAmount,
  };
}
