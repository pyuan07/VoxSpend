import { CurrencyCode, getCurrencyDecimalPlaces, getCurrencySymbol } from '../types/currency';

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
  const primaryCurrency = currency as CurrencyCode;
  const primarySymbol = getCurrencySymbol(primaryCurrency);
  
  // Show either symbol + amount OR amount + currency code, but not both
  const primary = primarySymbol && primarySymbol !== '$' 
    ? `${primarySymbol}${groupedAmount(safeAmount, currency)}`
    : `${groupedAmount(safeAmount, currency)} ${currency}`;

  // If no cross-currency conversion, just return primary
  if (!safeOriginalAmount || !originalCurrency || !safeExchangeRate) {
    return { primary };
  }

  // Secondary display: Account currency (what was deducted from account)
  const secondaryCurrency = originalCurrency as CurrencyCode;
  const secondarySymbol = getCurrencySymbol(secondaryCurrency);
  
  let secondary: string;
  if (compact) {
    // Compact format for lists: "SGD 10.00" or "10.00 USD" (show symbol OR code, not both)
    secondary = secondarySymbol && secondarySymbol !== '$'
      ? `${secondarySymbol}${groupedAmount(safeOriginalAmount, originalCurrency)}`
      : `${groupedAmount(safeOriginalAmount, originalCurrency)} ${originalCurrency}`;
  } else {
    // Full format: "SGD 10.00 from SGD Account" or "10.00 USD from USD Account"
    const fromText = translations.from || 'from';
    const accountText = translations.account || 'Account';
    const fullAccountText = showAccountInfo ? ` ${fromText} ${originalCurrency} ${accountText}` : '';
    const baseAmount = secondarySymbol && secondarySymbol !== '$'
      ? `${secondarySymbol}${groupedAmount(safeOriginalAmount, originalCurrency)}`
      : `${groupedAmount(safeOriginalAmount, originalCurrency)} ${originalCurrency}`;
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
  const currencyCode = currency as CurrencyCode;
  const symbol = getCurrencySymbol(currencyCode);
  
  // Show either symbol + amount OR amount + currency code, but not both
  return symbol && symbol !== '$'
    ? `${symbol}${amount.toFixed(2)}`
    : `${amount.toFixed(2)} ${currency}`;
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