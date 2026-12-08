import { cn } from "@/lib/utils";
import { useCallback, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { format } from "date-fns";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { ExpenseCategoryChart, MonthlyBarChart } from "@/components/reports/ReportCharts";
import { TopCategoryList } from "@/components/reports/TopCategoryList";
import { analyticsService, type CategorySummary, type ReportMonth } from "@/services/api/analyticsService";
import { useTransactionStore } from "@/stores/transactionStore";
import { CurrencyCodeType } from "@/types";

const TREND_MONTHS = 6;
const TOP_CATEGORIES = 5;

interface DashboardChartsProps {
  year: number;
  /** 1-12 */
  month: number;
  categories: CategorySummary[];
  totalExpenses: number;
  currency: CurrencyCodeType;
  /** Changes when a transaction is added, so the trend reloads. */
  refreshKey?: number;
  className?: string;
}

/**
 * The selected month's spending by category, and income vs expenses for the six months up to it.
 * Uses the same charts as the Reports page. The trend comes from the report endpoint, because the
 * dashboard's monthly analytics only cover the selected month.
 */
export const DashboardCharts = ({ year, month, categories, totalExpenses, currency, refreshKey, className }: DashboardChartsProps) => {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [trend, setTrend] = useState<ReportMonth[] | null>(null);

  const monthStart = format(new Date(year, month - 1, 1), "yyyy-MM-dd");
  const monthEnd = format(new Date(year, month, 0), "yyyy-MM-dd");

  useEffect(() => {
    let cancelled = false;
    analyticsService
      .getReport({ startDate: format(new Date(year, month - TREND_MONTHS, 1), "yyyy-MM-dd"), endDate: monthEnd })
      .then((report) => {
        if (!cancelled) setTrend(report.months);
      })
      .catch(() => {
        // The trend is extra; the rest of the dashboard still works without it.
        if (!cancelled) setTrend(null);
      });
    return () => {
      cancelled = true;
    };
  }, [year, month, monthEnd, refreshKey]);

  const openCategory = useCallback(
    (categoryId: number) => {
      useTransactionStore.setState((state) => ({
        filter: {
          ...state.filter,
          categoryIds: [categoryId],
          categoryId: undefined,
          type: undefined,
          currency: undefined,
          minAmount: undefined,
          maxAmount: undefined,
          searchTerm: "",
          startDate: monthStart,
          endDate: monthEnd,
          pageNumber: 1,
        },
        loadedPages: 1,
      }));
      navigate("/transactions");
    },
    [navigate, monthStart, monthEnd]
  );

  return (
    <div className={cn("mb-6 grid grid-cols-1 gap-4 sm:gap-6 lg:grid-cols-2", className)}>
      <Card>
        <CardHeader className="p-4 pb-2 sm:p-6 sm:pb-2">
          <CardTitle className="text-base">{t("reports.expenseByCategory")}</CardTitle>
        </CardHeader>
        <CardContent className="p-4 pt-0 sm:p-6 sm:pt-0">
          {categories.length === 0 ? (
            <p className="py-8 text-center text-sm text-muted-foreground">{t("reports.noExpenses")}</p>
          ) : (
            <>
              <ExpenseCategoryChart categories={categories} totalExpenses={totalExpenses} currency={currency} />
              <TopCategoryList
                categories={[...categories].sort((a, b) => b.totalAmount - a.totalAmount).slice(0, TOP_CATEGORIES)}
                currency={currency}
                onSelect={openCategory}
              />
            </>
          )}
        </CardContent>
      </Card>

      {trend && (
        <Card>
          <CardHeader className="p-4 pb-2 sm:p-6 sm:pb-2">
            <CardTitle className="text-base">{t("dashboardSummary.lastMonths", { count: TREND_MONTHS })}</CardTitle>
          </CardHeader>
          <CardContent className="p-4 pt-0 sm:p-6 sm:pt-0">
            {trend.some((m) => m.transactionCount > 0) ? (
              <MonthlyBarChart months={trend} currency={currency} />
            ) : (
              <p className="py-8 text-center text-sm text-muted-foreground">{t("dashboardSummary.noTrend")}</p>
            )}
          </CardContent>
        </Card>
      )}
    </div>
  );
};
