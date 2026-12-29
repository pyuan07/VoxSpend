import { useTranslation } from "react-i18next";
import { cn } from "@/lib/utils";
import type { BudgetState } from "@/services/api/budgetService";
import type { BudgetBadgeKind } from "@/lib/budgetPace";
import { budgetBadgeStyles, budgetStateStyles } from "./budgetStyles";

interface BudgetProgressBarProps {
  percent: number;
  state: BudgetState;
  label: string;
  className?: string;
  /** Where spending would be today if spread evenly over the month (0–100); drawn as a tick. */
  pacePercent?: number | null;
}

/** Horizontal bar filled to min(percent, 100), coloured by state. */
export const BudgetProgressBar = ({ percent, state, label, className, pacePercent }: BudgetProgressBarProps) => {
  const width = Math.max(0, Math.min(percent, 100));
  const bar = (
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
  if (pacePercent == null) return bar;
  const pace = Math.max(0, Math.min(pacePercent, 100));
  return (
    // Taps go through to the card, whose whole surface opens the transactions
    <div className="pointer-events-none relative">
      {bar}
      {/* "Today" tick: spending left of it is on track for the month */}
      <span
        className="absolute -top-1 h-[calc(100%+0.5rem)] w-0.5 -translate-x-1/2 rounded-full bg-foreground/70"
        style={{ left: `${pace}%` }}
        aria-hidden
      />
    </div>
  );
};

/** Small pill naming the state: on track / ahead of pace / near limit / over budget. */
export const BudgetStateBadge = ({ kind }: { kind: BudgetBadgeKind }) => {
  const { t } = useTranslation();
  return (
    <span
      className={cn(
        "inline-flex shrink-0 items-center rounded-full border px-2 py-0.5 text-xs font-medium",
        budgetBadgeStyles[kind]
      )}
    >
      {t(`budgetState.${kind}`)}
    </span>
  );
};
