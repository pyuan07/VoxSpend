import { useMemo } from "react";
import { useTranslation } from "react-i18next";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "./select";
import { currencyName } from "@/lib/travelHint";
import { CurrencyCodeType, getAllCurrencies, currencyChoices, getCurrencyInfo } from "../../types/currency";

interface CurrencySelectProps {
  value?: CurrencyCodeType;
  onValueChange: (value: CurrencyCodeType) => void;
  placeholder?: string;
  disabled?: boolean;
  showCommonOnly?: boolean;
  className?: string;
  /** Id for the trigger, so a <Label htmlFor> names it. */
  id?: string;
}

export function CurrencySelect({
  value,
  onValueChange,
  placeholder,
  disabled = false,
  showCommonOnly = true,
  className,
  id,
}: Readonly<CurrencySelectProps>) {
  const { t, i18n } = useTranslation();
  const language = i18n.language;
  const currencies = useMemo(() => {
    if (showCommonOnly) {
      return currencyChoices(value).map(code => getCurrencyInfo(code));
    }
    return getAllCurrencies();
  }, [showCommonOnly, value]);

  const sortedCurrencies = useMemo(() => {
    return currencies
      .map((currency) => ({ ...currency, name: currencyName(currency.code, language) }))
      .sort((a, b) => a.name.localeCompare(b.name, language));
  }, [currencies, language]);

  return (
    <Select value={value} onValueChange={onValueChange} disabled={disabled}>
      <SelectTrigger id={id} className={className}>
        <SelectValue placeholder={placeholder ?? t("selectCurrency")} />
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