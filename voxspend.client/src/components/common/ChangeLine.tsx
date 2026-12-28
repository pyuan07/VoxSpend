import { ArrowDown, ArrowUp, Minus } from "lucide-react";
import { useTranslation } from "react-i18next";
import { amountChange, type ChangeBasis } from "@/lib/amountChange";
import { formatCurrency } from "@/lib/formatters";
import { cn } from "@/lib/utils";
import { CurrencyCodeType } from "@/types";

interface ChangeLineProps {
  current: number;
  /** The figure compared with; nothing is shown while it isn't known. */
  previous: number | undefined;
  basis: ChangeBasis;
  currency: CurrencyCodeType;
  /** For spending, less is good (green); for income and net, more is. */
  lowerIsBetter?: boolean;
  className?: string;
}

const ICONS = { more: ArrowUp, less: ArrowDown, same: Minus };

/** "↑ $58.00 more than last month" under a total. */
export const ChangeLine = ({ current, previous, basis, currency, lowerIsBetter = false, className }: ChangeLineProps) => {
  const { t } = useTranslation();
  if (previous === undefined) return null;
  const { kind, amount } = amountChange(current, previous);
  const Icon = ICONS[kind];
  const good = kind === (lowerIsBetter ? "less" : "more");
  let tone = good ? "text-success" : "text-destructive";
  if (kind === "same") tone = "text-muted-foreground";
  return (
    <span className={cn("flex items-start gap-1 text-xs font-medium tabular-nums", tone, className)}>
      <Icon className="mt-0.5 h-3 w-3 shrink-0" aria-hidden />
      <span>{t(`ux.change.${kind}.${basis}`, { amount: formatCurrency(amount, currency) })}</span>
    </span>
  );
};
