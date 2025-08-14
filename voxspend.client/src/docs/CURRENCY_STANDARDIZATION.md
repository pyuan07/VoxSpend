# Currency Standardization Documentation

## Overview

This document describes the standardized currency implementation across VoxSpend frontend and backend systems.

## Architecture

### Frontend Structure

```
src/
├── types/
│   ├── currency.ts          # Complete currency definitions
│   └── index.ts              # Re-exports currency types
├── hooks/
│   └── useCurrency.ts        # Currency formatting hook
├── components/
│   └── ui/
│       └── currency-select.tsx  # Currency selection component
└── lib/
    └── formatters.ts         # Updated to use new currency system
```

### Backend Structure

```
VoxSpend.Data/
└── Enums/
    └── CurrencyCode.cs       # C# enum with 172 currencies
```

## Key Components

### 1. Currency Types (`types/currency.ts`)

- **`CurrencyCode`**: Enum containing all 172 currency codes matching backend
- **`CurrencyInfo`**: Interface with symbol, name, and decimal places
- **`CURRENCY_INFO`**: Complete mapping of all currency information
- **Helper functions**: `getCurrencySymbol()`, `getCurrencyName()`, etc.

### 2. Currency Hook (`hooks/useCurrency.ts`)

Updated hook providing:
- `formatCurrency()` - Format amounts with proper symbols and decimals
- `getCurrencySymbol()` - Get currency symbols
- `formatCurrencyWithColor()` - Color-coded formatting for income/expense
- `parseCurrencyAmount()` - Parse currency strings to numbers
- `isValidCurrencyCode()` - Validate currency codes

### 3. Currency Select Component (`components/ui/currency-select.tsx`)

Reusable currency selection dropdown with:
- All 172 currencies or common currencies only
- Search/filter capability
- Symbol and name display
- Sorted alphabetically by name

## Features

### ✅ Complete Currency Support
- **172 currencies** matching backend C# enum exactly
- Includes symbols, names, and correct decimal places
- Covers all major and minor world currencies

### ✅ Proper Decimal Handling
- Most currencies: 2 decimal places
- Zero-decimal currencies: JPY, KRW, VND, etc.
- Three-decimal currencies: BHD, JOD, KWD, etc.

### ✅ Type Safety
- Strong TypeScript typing throughout
- Compile-time validation of currency codes
- Prevents invalid currency usage

### ✅ Consistent Formatting
- Standardized number formatting using `Intl.NumberFormat`
- Proper symbol placement
- Respects currency-specific decimal places

## Usage Examples

### Basic Currency Formatting

```typescript
import { formatCurrency } from '@/lib/formatters';
import { CurrencyCode } from '@/types/currency';

// Format with symbol
const usd = formatCurrency(1234.56, CurrencyCode.USD); // "$1,234.56"
const jpy = formatCurrency(1234, CurrencyCode.JPY);    // "¥1,234"
const bhd = formatCurrency(123.456, CurrencyCode.BHD); // ".د.ب123.456"
```

### Using the Currency Hook

```typescript
import { useCurrency } from '@/hooks/useCurrency';

function MyComponent() {
  const { formatCurrency, getCurrencySymbol } = useCurrency();
  
  return (
    <div>
      <span>{formatCurrency(100.50, 'EUR')}</span>
      <span>{getCurrencySymbol('GBP')}</span>
    </div>
  );
}
```

### Currency Selection Component

```typescript
import { CurrencySelect } from '@/components/ui/currency-select';

function SettingsForm() {
  const [currency, setCurrency] = useState<CurrencyCodeType>('USD');
  
  return (
    <CurrencySelect
      value={currency}
      onValueChange={setCurrency}
      showCommonOnly={true}
      placeholder="Choose currency"
    />
  );
}
```

### Getting Currency Information

```typescript
import { getCurrencyInfo, getAllCurrencies, getCommonCurrencies } from '@/types/currency';

// Get specific currency info
const usdInfo = getCurrencyInfo(CurrencyCode.USD);
// { code: 'USD', symbol: '$', name: 'US Dollar', decimalPlaces: 2 }

// Get all supported currencies
const allCurrencies = getAllCurrencies();

// Get commonly used currencies for UI
const commonCurrencies = getCommonCurrencies();
```

## Migration Guide

### From Old System

If migrating from the old currency system:

1. **Replace old imports:**
   ```typescript
   // Old
   import { CurrencyCode, CurrencyCodeType } from '../types';
   
   // New
   import { CurrencyCode, CurrencyCodeType, getCurrencySymbol } from '../types/currency';
   ```

2. **Update symbol access:**
   ```typescript
   // Old
   const symbol = CurrencyCode[currencyCode]?.symbol;
   
   // New
   const symbol = getCurrencySymbol(currencyCode);
   ```

3. **Use proper decimal places:**
   ```typescript
   // Old (always 2 decimals)
   const formatted = amount.toFixed(2);
   
   // New (currency-appropriate decimals)
   const formatted = formatCurrency(amount, currencyCode);
   ```

## Backend Integration

### C# Enum Compatibility

The frontend `CurrencyCode` enum exactly matches the backend `VoxSpend.Data.Enums.CurrencyCode`:

```csharp
public enum CurrencyCode
{
    AED, AFN, ALL, AMD, ANG, AOA, ARS, AUD, AWG, AZN,
    // ... 162 more currencies
    ZAR, ZMW, ZWL
}
```

### API Integration

When sending/receiving currency data:

```typescript
// API requests automatically serialize enum values as strings
const request: CreateTransactionRequest = {
  amount: 100.50,
  currency: CurrencyCode.USD, // Sends as "USD"
  // ... other fields
};

// API responses can be cast to proper types
const transaction = response.data as Transaction;
const symbol = getCurrencySymbol(transaction.currency as CurrencyCode);
```

## Best Practices

### ✅ Do's

1. **Always use the currency helper functions**
   ```typescript
   getCurrencySymbol(code), getCurrencyName(code), etc.
   ```

2. **Use the CurrencySelect component for UI**
   ```typescript
   <CurrencySelect value={currency} onValueChange={setCurrency} />
   ```

3. **Validate currency codes**
   ```typescript
   if (isValidCurrencyCode(userInput)) {
     // Process valid currency
   }
   ```

4. **Use proper decimal places**
   ```typescript
   const decimals = getCurrencyDecimalPlaces(currency);
   ```

### ❌ Don'ts

1. **Don't hardcode currency symbols**
   ```typescript
   // Wrong
   const symbol = currency === 'USD' ? '$' : '€';
   
   // Right
   const symbol = getCurrencySymbol(currency);
   ```

2. **Don't assume 2 decimal places**
   ```typescript
   // Wrong
   amount.toFixed(2);
   
   // Right
   formatCurrency(amount, currency);
   ```

3. **Don't access enum properties directly**
   ```typescript
   // Wrong (old system)
   CurrencyCode[code].symbol;
   
   // Right
   getCurrencySymbol(code);
   ```

## Testing

Run currency standardization tests:

```typescript
import { testCurrencyStandardization } from '@/utils/currencyTest';

// In development console
testCurrencyStandardization();
```

## Support

The standardized system supports:
- ✅ **172 world currencies**
- ✅ **Proper decimal places** (0, 2, or 3 depending on currency)
- ✅ **Unicode symbols** for all currencies
- ✅ **Frontend/backend consistency**
- ✅ **Type safety** throughout the application
- ✅ **Internationalization** ready

## Conclusion

This currency standardization provides a robust, type-safe, and internationally compliant currency system that ensures consistency between frontend and backend while supporting all major world currencies with proper formatting and display.