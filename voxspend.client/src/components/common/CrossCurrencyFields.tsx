import type { ReactNode } from "react";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import type { RateMode } from "@/hooks/useExchangeRateConversion";

interface CrossCurrencyFieldsProps {
  title: string;
  radioGroupName: string;
  setRateLabel: string;
  setAmountLabel: string;
  rateMode: RateMode;
  onRateModeChange: (mode: RateMode) => void;
  rateInputId: string;
  rateLabel: string;
  rateValue: string;
  onRateChange: (value: string) => void;
  ratePlaceholder: string;
  amountInputId: string;
  amountLabel: string;
  amountValue: string;
  onAmountChange: (value: string) => void;
  amountPlaceholder: string;
  baseCurrency: string;
  quoteCurrency: string;
  /** Currency shown in parentheses after `amountLabel` (e.g. target account currency). */
  amountCurrency: string;
  amountWarning?: string | null;
  children?: ReactNode;
}

export function CrossCurrencyFields({
  title,
  radioGroupName,
  setRateLabel,
  setAmountLabel,
  rateMode,
  onRateModeChange,
  rateInputId,
  rateLabel,
  rateValue,
  onRateChange,
  ratePlaceholder,
  amountInputId,
  amountLabel,
  amountValue,
  onAmountChange,
  amountPlaceholder,
  baseCurrency,
  quoteCurrency,
  amountCurrency,
  amountWarning,
  children,
}: Readonly<CrossCurrencyFieldsProps>) {
  return (
    <div className="space-y-4 rounded-lg border border-primary/30 bg-primary/10 p-4">
      <div className="flex flex-wrap items-center gap-x-4 gap-y-1">
        <h4 className="text-sm font-medium">{title}</h4>
        <div className="flex items-center gap-4">
          <label className="flex items-center gap-1.5 text-sm [@media(pointer:coarse)]:min-h-11">
            <input
              type="radio"
              name={radioGroupName}
              checked={rateMode === "rate"}
              onChange={() => onRateModeChange("rate")}
            />
            {setRateLabel}
          </label>
          <label className="flex items-center gap-1.5 text-sm [@media(pointer:coarse)]:min-h-11">
            <input
              type="radio"
              name={radioGroupName}
              checked={rateMode === "amount"}
              onChange={() => onRateModeChange("amount")}
            />
            {setAmountLabel}
          </label>
        </div>
      </div>

      <div className="grid grid-cols-2 gap-4">
        <div className="space-y-2">
          <Label htmlFor={rateInputId} className="text-sm">
            {rateLabel}
            <span className="ml-1 text-xs text-muted-foreground">
              (1 {baseCurrency} = ? {quoteCurrency})
            </span>
          </Label>
          <Input
            id={rateInputId}
            type="number"
            step="0.0001"
            min="0.0001"
            value={rateValue}
            onChange={(e) => onRateChange(e.target.value)}
            placeholder={ratePlaceholder}
            disabled={rateMode === "amount"}
            className={rateMode === "amount" ? "bg-muted" : ""}
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor={amountInputId} className="text-sm">
            {amountLabel}
            <span className="ml-1 text-xs text-muted-foreground">({amountCurrency})</span>
          </Label>
          <Input
            id={amountInputId}
            type="number"
            step="0.01"
            min="0.01"
            value={amountValue}
            onChange={(e) => onAmountChange(e.target.value)}
            placeholder={amountPlaceholder}
            disabled={rateMode === "rate"}
            className={rateMode === "rate" ? "bg-muted" : ""}
          />
          {amountWarning && <p className="text-xs text-warning">{amountWarning}</p>}
        </div>
      </div>

      {children}
    </div>
  );
}
