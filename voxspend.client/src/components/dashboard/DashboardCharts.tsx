import { useEffect, useState } from "react";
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

interface MonthCardProps {
  year: number;
  /** 1-12 */
  month: number;
  currency: CurrencyCodeType;
  className?: string;
}

interface CategoryBreakdownCardProps extends MonthCardProps {
  categories: CategorySummary[];
  totalExpenses: number;
}

const isoDay = (date: Date) => format(date, "yyyy-MM-dd");
const lastDay = (year: number, month: number) => isoDay(new Date(year, month, 0));

/** The selected month's spending by category, with the same charts as the Reports page. */
export const CategoryBreakdownCard = ({ year, month, categories, totalExpenses, currency, className }: CategoryBreakdownCardProps) => {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const showOnly = useTransactionStore((state) => state.showOnly);

  const openCategory = (categoryId: number) => {
    showOnly({
      categoryIds: [categoryId],
      startDate: isoDay(new Date(year, month - 1, 1)),
      endDate: lastDay(year, month),
    });
    void navigate("/transactions");
  };

  return (
    <Card className={className}>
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
  );
};

interface TrendCardProps extends MonthCardProps {
  /** Changes when a transaction is added, so the trend reloads. */
  refreshKey?: number;
}

/**
 * Income vs expenses for the six months up to the selected one. It comes from the report endpoint,
 * because the dashboard's monthly analytics only cover the selected month.
 */
export const TrendCard = ({ year, month, currency, refreshKey, className }: TrendCardProps) => {
  const { t } = useTranslation();
  const [trend, setTrend] = useState<ReportMonth[] | null>(null);

  useEffect(() => {
    let cancelled = false;
    analyticsService
      .getReport({ startDate: isoDay(new Date(year, month - TREND_MONTHS, 1)), endDate: lastDay(year, month) })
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
  }, [year, month, refreshKey]);

  if (!trend) return null;
  return (
    <Card className={className}>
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
  );
};
