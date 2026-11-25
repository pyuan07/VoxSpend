/**
 * Custom hook for currency-related operations
 * Updated to use standardized currency system
 */

import { useCallback } from 'react';
import { CurrencyCode, CurrencyCodeType, getCurrencySymbol, getCurrencyDecimalPlaces } from '../types/currency';
import { useAuthStore } from '../stores/authStore';

export const useCurrency = () => {
  const { user } = useAuthStore();

  /**
   * Format currency using user's default currency or specified currency
   */
  const formatCurrency = useCallback((
    amount: number, 
    currencyCode?: CurrencyCodeType,
    includeSymbol: boolean = true
  ): string => {
    const currency = (currencyCode || user?.defaultCurrency || 'USD') as CurrencyCode;
    const decimalPlaces = getCurrencyDecimalPlaces(currency);
    const symbol = getCurrencySymbol(currency);
    
    // Format the number with appropriate decimal places
    const formattedAmount = new Intl.NumberFormat('en-US', {
      minimumFractionDigits: decimalPlaces,
      maximumFractionDigits: decimalPlaces,
    }).format(amount);

    return includeSymbol ? `${symbol}${formattedAmount}` : formattedAmount;
  }, [user?.defaultCurrency]);

  /**
   * Get currency symbol for user's default currency or specified currency
   */
  const getCurrencySymbolFor = useCallback((
    currencyCode?: CurrencyCodeType
  ): string => {
    const currency = (currencyCode || user?.defaultCurrency || 'USD') as CurrencyCode;
    return getCurrencySymbol(currency);
  }, [user?.defaultCurrency]);

  /**
   * Format currency with color coding for income/expense
   */
  const formatCurrencyWithColor = useCallback((
    amount: number, 
    type?: number,
    currencyCode?: CurrencyCodeType
  ): {
    formatted: string;
    colorClass: string;
    prefix: string;
  } => {
    const isExpense = type === 0 || amount < 0;
    const formatted = formatCurrency(Math.abs(amount), currencyCode);
    
    return {
      formatted,
      colorClass: isExpense ? 'text-destructive' : 'text-success',
      prefix: isExpense ? '-' : '+'
    };
  }, [formatCurrency]);

  /**
   * Get user's default currency
   */
  const defaultCurrency = (user?.defaultCurrency || 'USD') as CurrencyCode;

  /**
   * Check if currency code is valid
   */
  const isValidCurrencyCode = useCallback((code: string): code is CurrencyCode => {
    return Object.values(CurrencyCode).includes(code as CurrencyCode);
  }, []);

  /**
   * Parse currency amount from string
   */
  const parseCurrencyAmount = useCallback((value: string): number => {
    const cleaned = value.replace(/[^\d.-]/g, '');
    return parseFloat(cleaned) || 0;
  }, []);

  return {
    formatCurrency,
    getCurrencySymbol: getCurrencySymbolFor,
    formatCurrencyWithColor,
    defaultCurrency,
    isValidCurrencyCode,
    parseCurrencyAmount,
  };
};