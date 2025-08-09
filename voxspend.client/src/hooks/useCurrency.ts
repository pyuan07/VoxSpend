/**
 * Custom hook for currency-related operations
 */

import { useCallback } from 'react';
import { CurrencyCodeType } from '../types';
import { formatCurrency as formatCurrencyUtil, getCurrencySymbol } from '../lib/formatters';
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
    const currency = currencyCode || (user?.defaultCurrency as CurrencyCodeType) || 'USD';
    return formatCurrencyUtil(amount, currency, includeSymbol);
  }, [user?.defaultCurrency]);

  /**
   * Get currency symbol for user's default currency or specified currency
   */
  const getCurrencySymbolFor = useCallback((
    currencyCode?: CurrencyCodeType
  ): string => {
    const currency = currencyCode || (user?.defaultCurrency as CurrencyCodeType) || 'USD';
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
      colorClass: isExpense ? 'text-red-600' : 'text-green-600',
      prefix: isExpense ? '-' : '+'
    };
  }, [formatCurrency]);

  /**
   * Get user's default currency
   */
  const defaultCurrency = user?.defaultCurrency as CurrencyCodeType || 'USD';

  return {
    formatCurrency,
    getCurrencySymbol: getCurrencySymbolFor,
    formatCurrencyWithColor,
    defaultCurrency,
  };
};