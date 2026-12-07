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
  const exchangeRateRef = useRef(exchangeRate);
  exchangeRateRef.current = exchangeRate;
  const targetAmountRef = useRef(targetAmount);
  targetAmountRef.current = targetAmount;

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
      setRateMode('rate');
      return;
    }

    if (fromCurrency === toCurrency) {
      setExchangeRate(sameCurrencyRate);
      setTargetAmount('');
      setRateMode('rate');
      return;
    }

    const applyUnavailableFallback = () => {
      if (fallbackRateOnUnavailable !== undefined) {
        setExchangeRate(fallbackRateOnUnavailable);
        setRateMode('rate');
        recalculate(primaryAmountRef.current, fallbackRateOnUnavailable, '', 'rate');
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
          setRateMode('rate');
          recalculate(primaryAmountRef.current, formatted, '', 'rate');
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
      recalculate(primaryAmountRef.current, value, targetAmountRef.current);
    },
    [recalculate]
  );

  const handleTargetAmountChange = useCallback(
    (value: string) => {
      setTargetAmount(value);
      recalculate(primaryAmountRef.current, exchangeRateRef.current, value);
    },
    [recalculate]
  );

  const syncWithPrimaryAmount = useCallback(
    (nextPrimary: string) => {
      if (nextPrimary && (exchangeRateRef.current || (rateModeRef.current === 'amount' && targetAmountRef.current))) {
        recalculate(nextPrimary, exchangeRateRef.current, targetAmountRef.current);
      }
    },
    [recalculate]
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
