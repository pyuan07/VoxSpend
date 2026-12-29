import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { AlertTriangle, ChevronRight } from "lucide-react";
import { formatCurrency } from "@/lib/formatters";
import type { CurrencyCodeType } from "@/types";
import { cn } from "@/lib/utils";
import { budgetService, type BudgetStatus } from "@/services/api/budgetService";
import { useCategoryDisplayName } from "./budgetStyles";

interface BudgetAlertBannerProps {
  status: BudgetStatus;
  /** Show a link to the Budgets page (used on the dashboard). */
  showLink?: boolean;
  className?: string;
}

/**
 * In-app alert listing budgets at or over 80% of their limit for the month.
 * Renders nothing while every budget is on track.
 */
export const BudgetAlertBanner = ({ status, showLink = false, className }: BudgetAlertBannerProps) => {
  const { t } = useTranslation();
  const categoryName = useCategoryDisplayName();

  const flagged = status.items.filter((item) => item.state !== "ok");
  if (flagged.length === 0) return null;

  // Count from the same items the lists below name, so the title and the names always agree.
  const inState = (state: "exceeded" | "warning") => flagged.filter((item) => item.state === state);
  const exceededCount = inState("exceeded").length;
  const warningCount = inState("warning").length;
  const exceeded = exceededCount > 0;
  const namesIn = (state: "exceeded" | "warning") =>
    inState(state).map((item) => categoryName(item.categoryName)).join(", ");
  const over = namesIn("exceeded");
  const near = namesIn("warning");
  const overAmount = inState("exceeded").reduce((sum, item) => sum - item.remaining, 0);
  let title = t("budgetAlert.warningTitle", { count: warningCount });
  if (exceeded) {
    // A budget counts as exceeded once it is fully spent, so nothing may be over yet
    title =
      overAmount > 0
        ? t("budgetAlert.exceededTitle", {
            count: exceededCount,
            amount: formatCurrency(overAmount, status.currency as CurrencyCodeType),
          })
        : t("budgetAlert.usedUpTitle", { count: exceededCount });
  }

  return (
    <div
      role="alert"
      className={cn(
        "flex items-start gap-3 rounded-lg border p-4",
        exceeded ? "border-expense/30 bg-expense/10" : "border-warning-surface/40 bg-warning-surface/15",
        className
      )}
    >
      <AlertTriangle
        className={cn("mt-0.5 h-5 w-5 shrink-0", exceeded ? "text-expense" : "text-warning")}
        aria-hidden="true"
      />
      <div className="min-w-0 flex-1">
        <p className="font-medium text-foreground">{title}</p>
        {over && <p className="mt-0.5 break-words text-sm text-muted-foreground">{t(overAmount > 0 ? "budgetAlert.overList" : "budgetAlert.usedUpList", { names: over })}</p>}
        {near && <p className="mt-0.5 break-words text-sm text-muted-foreground">{t("budgetAlert.nearList", { names: near })}</p>}
      </div>
      {showLink && (
        <Link
          to="/budgets"
          data-touch-hitarea
          className="inline-flex shrink-0 items-center gap-0.5 self-center rounded text-sm font-medium text-primary hover:underline focus:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          {t("budgetAlert.viewBudgets")}
          <ChevronRight className="h-4 w-4" aria-hidden="true" />
        </Link>
      )}
    </div>
  );
};

/**
 * Loads budget status for a month and shows the alert banner when something needs attention.
 * Failures are silent: the dashboard should not break because budgets could not load.
 */
export const DashboardBudgetAlert = ({ year, month }: { year: number; month: number }) => {
  const [status, setStatus] = useState<BudgetStatus | null>(null);

  useEffect(() => {
    let cancelled = false;
    budgetService
      .getStatus(year, month)
      .then((result) => {
        if (!cancelled) setStatus(result);
      })
      .catch(() => {
        if (!cancelled) setStatus(null);
      });
    return () => {
      cancelled = true;
    };
  }, [year, month]);

  if (!status) return null;
  return <BudgetAlertBanner status={status} showLink className="mb-6" />;
};
