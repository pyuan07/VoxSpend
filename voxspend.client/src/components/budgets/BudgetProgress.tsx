import { useTranslation } from "react-i18next";
import { cn } from "@/lib/utils";
import type { BudgetState } from "@/services/api/budgetService";
import { budgetStateStyles } from "./budgetStyles";

interface BudgetProgressBarProps {
  percent: number;
  state: BudgetState;
  label: string;
  className?: string;
}

/** Horizontal bar filled to min(percent, 100), coloured by state. */
export const BudgetProgressBar = ({ percent, state, label, className }: BudgetProgressBarProps) => {
  const width = Math.max(0, Math.min(percent, 100));
  return (
    <div
      role="progressbar"
      aria-label={label}
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={Math.round(width)}
      className={cn("h-2.5 w-full overflow-hidden rounded-full bg-muted", className)}
    >
      <div
        className={cn("h-full rounded-full transition-[width] duration-500", budgetStateStyles[state].bar)}
        style={{ width: `${width}%` }}
      />
    </div>
  );
};

/** Small pill naming the state: on track / near limit / over budget. */
export const BudgetStateBadge = ({ state }: { state: BudgetState }) => {
  const { t } = useTranslation();
  return (
    <span
      className={cn(
        "inline-flex shrink-0 items-center rounded-full border px-2 py-0.5 text-xs font-medium",
        budgetStateStyles[state].badge
      )}
    >
      {t(`budgetState.${state}`)}
    </span>
  );
};
