import { useMemo } from "react";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "./select";
import { CurrencyCode, CurrencyCodeType, getAllCurrencies, getCommonCurrencies, getCurrencyInfo } from "../../types/currency";

interface CurrencySelectProps {
  value?: CurrencyCodeType;
  onValueChange: (value: CurrencyCodeType) => void;
  placeholder?: string;
  disabled?: boolean;
  showCommonOnly?: boolean;
  className?: string;
}

export function CurrencySelect({
  value,
  onValueChange,
  placeholder = "Select currency",
  disabled = false,
  showCommonOnly = false,
  className,
}: CurrencySelectProps) {
  const currencies = useMemo(() => {
    if (showCommonOnly) {
      return getCommonCurrencies().map(code => getCurrencyInfo(code));
    }
    return getAllCurrencies();
  }, [showCommonOnly]);

  const sortedCurrencies = useMemo(() => {
    return currencies.sort((a, b) => a.name.localeCompare(b.name));
  }, [currencies]);

  return (
    <Select value={value} onValueChange={onValueChange} disabled={disabled}>
      <SelectTrigger className={className}>
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent>
        {sortedCurrencies.map((currency) => (
          <SelectItem key={currency.code} value={currency.code}>
            <div className="flex items-center gap-2">
              <span className="font-mono text-xs bg-muted px-1.5 py-0.5 rounded">
                {currency.code}
              </span>
              <span className="font-medium">{currency.symbol}</span>
              <span className="text-muted-foreground">{currency.name}</span>
            </div>
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}