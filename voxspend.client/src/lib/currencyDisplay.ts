import { CurrencyCode, getCurrencyDecimalPlaces } from '../types/currency';
import { currencyPrefix } from './formatters';

/** "$12.50", "RM12.50", "ARS 12.50": the same style as the totals (formatCurrency), sign added by the caller. */
const withPrefix = (value: number, currency: string): string =>
  `${currencyPrefix(currency as CurrencyCode)}${groupedAmount(value, currency)}`;

/** Absolute amount with thousands separators and the currency's own decimals: 6,500.00, ¥1,200. */
const groupedAmount = (value: number, currency: string): string => {
  const decimals = getCurrencyDecimalPlaces(currency as CurrencyCode);
  return new Intl.NumberFormat('en-US', { minimumFractionDigits: decimals, maximumFractionDigits: decimals }).format(Math.abs(value));
};

export interface CrossCurrencyDisplay {
  primary: string;        // "TWD 300.00"
  secondary?: string;     // "SGD 10.00 from SGD Account"
  rate?: string;          // "Rate: 1 SGD = 30 TWD"
  showRate?: boolean;     // Whether to show exchange rate
}

export interface CurrencyDisplayOptions {
  showAccountInfo?: boolean;  // Show "from SGD Account"
  showExchangeRate?: boolean; // Show exchange rate
  compact?: boolean;          // Compact display for lists
  translations?: {           // Translation strings
    rate?: string;           // "Rate:" or translated equivalent
    from?: string;           // "from" or translated equivalent
    account?: string;        // "Account" or translated equivalent
  };
}

/**
 * Format cross-currency transaction display
 * Shows transaction currency primary, account currency secondary
 */
export function formatCrossCurrencyDisplay(
  amount: number,
  currency: string,
  originalAmount?: number | null,
  originalCurrency?: string | null,
  exchangeRate?: number | null,
  options: CurrencyDisplayOptions = {}
): CrossCurrencyDisplay {
  const {
    showAccountInfo = true,
    showExchangeRate = false,
    compact = false,
    translations = {}
  } = options;

  // Validate and sanitize inputs
  const safeAmount = isNaN(amount) || amount === null || amount === undefined ? 0 : amount;
  const safeOriginalAmount = isNaN(originalAmount as number) || originalAmount === null || originalAmount === undefined ? 0 : originalAmount;
  const safeExchangeRate = isNaN(exchangeRate as number) || exchangeRate === null || exchangeRate === undefined ? 0 : exchangeRate;

  // Primary display: Transaction currency (what user actually paid)
  const primary = withPrefix(safeAmount, currency);

  // If no cross-currency conversion, just return primary
  if (!safeOriginalAmount || !originalCurrency || !safeExchangeRate) {
    return { primary };
  }

  // Secondary display: Account currency (what was deducted from account)
  let secondary: string;
  if (compact) {
    // Compact format for lists: "S$10.00"
    secondary = withPrefix(safeOriginalAmount, originalCurrency);
  } else {
    // Full format: "SGD 10.00 from SGD Account" or "10.00 USD from USD Account"
    const fromText = translations.from || 'from';
    const accountText = translations.account || 'Account';
    const fullAccountText = showAccountInfo ? ` ${fromText} ${originalCurrency} ${accountText}` : '';
    const baseAmount = withPrefix(safeOriginalAmount, originalCurrency);
    secondary = `${baseAmount}${fullAccountText}`;
  }

  // Exchange rate display - always show as: 1 account_currency = X transaction_currency
  let rate: string | undefined;
  if (showExchangeRate && safeExchangeRate > 0) {
    // Always show rate as: 1 [account currency] = X [transaction currency]
    // This matches the UI input format and user expectations
    const rateText = translations.rate || 'Rate';
    rate = `${rateText}: 1 ${originalCurrency} = ${safeExchangeRate.toFixed(4)} ${currency}`;
  }

  return {
    primary,
    secondary,
    rate,
    showRate: showExchangeRate
  };
}

/**
 * Simple currency formatter for single currency amounts
 */
export function formatSingleCurrency(
  amount: number,
  currency: string
): string {
  return withPrefix(amount, currency);
}

/**
 * Determine if transaction is cross-currency
 */
export function isCrossCurrency(
  currency: string,
  originalCurrency?: string | null
): boolean {
  return !!(originalCurrency && originalCurrency !== currency);
}

/**
 * Get account impact amount (what was actually deducted/added to account)
 */
export function getAccountImpactAmount(
  amount: number,
  originalAmount?: number | null,
  exchangeRate?: number | null
): number {
  // If cross-currency, return the converted amount (originalAmount * exchangeRate)
  if (originalAmount && exchangeRate) {
    return originalAmount * exchangeRate;
  }
  // Otherwise, return the transaction amount
  return amount;
}