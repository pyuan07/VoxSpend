/**
 * Utility functions for formatting values
 * Updated to use standardized currency system
 */

import { CurrencyCode, CurrencyCodeType, getCurrencySymbol, getCurrencyDecimalPlaces } from "../types/currency";

/**
 * Format a number as currency with the specified currency code
 * @param amount The amount to format
 * @param currencyCode The currency code (e.g., 'USD', 'EUR')
 * @param includeSymbol Whether to include the currency symbol (default: true)
 * @returns Formatted currency string
 */
/**
 * The prefix to show before an amount: the currency's symbol, unless it is a bare "$" that could be
 * several currencies (ARS, CLP, …), where the code is clearer ("ARS 1,200.00"). "$" alone means USD.
 */
export const currencyPrefix = (currencyCode: CurrencyCodeType): string => {
  const symbol = getCurrencySymbol(currencyCode as CurrencyCode);
  if (!symbol || (symbol === '$' && currencyCode !== CurrencyCode.USD)) return `${currencyCode} `;
  return symbol;
};

export const formatCurrency = (
  amount: number, 
  currencyCode: CurrencyCodeType = CurrencyCode.USD,
  includeSymbol: boolean = true
): string => {
  const currency = currencyCode as CurrencyCode;
  const symbol = currencyPrefix(currencyCode);
  const decimalPlaces = getCurrencyDecimalPlaces(currency);
  
  // Handle undefined/null/NaN values
  const safeAmount = (amount && !isNaN(amount)) ? amount : 0;
  
  // Format the number with the correct decimal places based on currency
  const formatter = new Intl.NumberFormat('en-US', {
    minimumFractionDigits: decimalPlaces,
    maximumFractionDigits: decimalPlaces,
  });
  
  const formattedAmount = formatter.format(Math.abs(safeAmount));
  // The sign goes before the symbol: −RM1,830.55, not RM-1,830.55. A real minus sign (U+2212), as the
  // lists use: a hyphen is narrower and sits lower, so it looks detached from the number in large type.
  const sign = safeAmount < 0 && Number(formattedAmount.replace(/,/g, '')) !== 0 ? '\u2212' : '';

  return includeSymbol ? `${sign}${symbol}${formattedAmount}` : `${sign}${formattedAmount}`;
};

/**
 * Get currency symbol from currency code
 * @param currencyCode The currency code (e.g., "USD")
 * @returns The currency symbol (e.g., "$")
 */
export const getCurrencySymbolFromCode = (currencyCode: CurrencyCodeType = CurrencyCode.USD): string => {
  const currency = currencyCode as CurrencyCode;
  return getCurrencySymbol(currency);
};

/**
 * Formats a percentage
 * @param value The value as a decimal (e.g., 0.15 for 15%)
 * @param decimals Number of decimal places
 * @returns Formatted percentage string
 */
export const formatPercentage = (value: number, decimals: number = 1): string => {
  const safeValue = (value && !isNaN(value)) ? value : 0;
  return `${(safeValue * 100).toFixed(decimals)}%`;
};

/**
 * Truncates a string to a specified length and adds ellipsis if needed
 * @param text - The string to truncate
 * @param maxLength - Maximum length before truncation
 * @returns Truncated string
 */
export const truncateText = (text: string, maxLength: number = 30): string => {
  if (!text) return '';
  return text.length > maxLength 
    ? `${text.substring(0, maxLength)}...` 
    : text;
};

/**
 * Formats a number with thousand separators
 * @param value - The number to format
 * @returns Formatted number string
 */
export const formatNumber = (value: number): string => {
  return new Intl.NumberFormat().format(value);
}; 