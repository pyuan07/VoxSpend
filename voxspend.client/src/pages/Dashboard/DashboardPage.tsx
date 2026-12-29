import { useCallback, useEffect, useState } from "react";
import { useQuickAddStore } from "@/stores/quickAddStore";
import { useTranslation } from "react-i18next";
import TransactionSummary from "../../components/dashboard/TransactionSummary";
import { CategoryBreakdownCard, TrendCard } from "../../components/dashboard/DashboardCharts";
import { RecentTransactions } from "../../components/dashboard/RecentTransactions";
import { CaptureBar } from "../../components/dashboard/CaptureBar";
import { MonthSummaryCard } from "../../components/dashboard/MonthSummaryCard";
import MonthSelector from "../../components/dashboard/MonthSelector";
import { PageWrapper } from "../../components/common";
import { analyticsService, DashboardAnalytics } from "../../services/api/analyticsService";
import { useAsyncOperation } from "../../hooks/useAsyncOperation";
import { CurrencyCode, CurrencyCodeType } from "@/types";
import { PageHeader } from "@/components/ui/page-header";
import { DashboardBudgetAlert } from "@/components/budgets/BudgetAlert";
import { Link } from "react-router-dom";
import { Mic } from "lucide-react";
import { Button } from "@/components/ui/button";
import { LoadingState } from "@/components/ui/loading-state";
import { ErrorState } from "@/components/ui/error-state";
import { cn } from "@/lib/utils";

const DashboardPage = () => {
  const { t } = useTranslation();
  const { data: analytics, loading, error, execute, retry } = useAsyncOperation<DashboardAnalytics>({
    initialLoading: true,
  });

  // Current month/year state
  const currentDate = new Date();
  const [selectedYear, setSelectedYear] = useState(currentDate.getFullYear());
  const [selectedMonth, setSelectedMonth] = useState(currentDate.getMonth() + 1);
  const savedAt = useQuickAddStore((state) => state.savedAt);
  const openQuickAdd = useQuickAddStore((state) => state.open);

  const loadAnalytics = useCallback(
    () => analyticsService.getMonthlyAnalytics(selectedYear, selectedMonth),
    [selectedYear, selectedMonth],
  );

  const handleRetry = () => retry(loadAnalytics).catch(() => undefined);

  const handleMonthChange = (year: number, month: number) => {
    setSelectedYear(year);
    setSelectedMonth(month);
  };

  useEffect(() => {
    // The error is shown from `error`; don't leave the rejection unhandled
    execute(loadAnalytics).catch(() => undefined);
    // savedAt: refresh after a transaction is added from the bottom bar or header
  }, [execute, loadAnalytics, savedAt]);

  const currencyCode = analytics?.currency as CurrencyCodeType || CurrencyCode.USD;
  const isCurrentMonth = selectedYear === currentDate.getFullYear() && selectedMonth === currentDate.getMonth() + 1;
  const nothingThisMonth = !!analytics && analytics.totalExpenses === 0 && analytics.totalIncome === 0;
  
  // The running month is compared with the same days of last month, not with all of it
  const basis = analytics?.comparedToSameDays ? "sameDays" : "lastMonth";
  // Nothing recorded then (a new user), or an API that doesn't send it yet: no comparison to show
  const previous =
    analytics && (analytics.previousExpenses || analytics.previousIncome)
      ? { expenses: analytics.previousExpenses ?? 0, income: analytics.previousIncome ?? 0 }
      : undefined;
  const previousNet = previous && previous.income - previous.expenses;

  const summaries = analytics ? [
    {
      id: 1,
      title: t('reports.expenses'),
      amount: analytics.totalExpenses,
      previous: previous?.expenses,
      currency: currencyCode,
    },
    {
      id: 2,
      title: t('reports.income'),
      amount: analytics.totalIncome,
      previous: previous?.income,
      currency: currencyCode,
    },
    {
      id: 3, 
      title: t('reports.net'),
      amount: analytics.netIncome,
      previous: previousNet,
      currency: currencyCode,
    },
  ] : [];

  const renderBody = () => {
    if (!analytics && loading) return <LoadingState message={t('ui.common.loadingDashboard')} />;
    if (error) return <ErrorState message={error} onRetry={handleRetry} />;
    return (
          <div className={cn("transition-opacity", loading && "pointer-events-none opacity-60")} aria-busy={loading}>
          {/* Getting started: nothing recorded yet this month */}
          {isCurrentMonth && nothingThisMonth && (
            <div className="mb-6 flex flex-col gap-3 rounded-xl border border-primary/30 bg-primary/5 p-5 sm:flex-row sm:items-center">
              <Mic className="h-8 w-8 shrink-0 text-primary" aria-hidden />
              <div className="flex-1">
                <h2 className="font-semibold text-foreground">{t('onboarding.dashboardEmpty.title')}</h2>
                <p className="text-sm text-muted-foreground">{t('onboarding.dashboardEmpty.description')}</p>
              </div>
              <div className="flex flex-wrap items-center gap-3">
                <Button onClick={openQuickAdd} className="gap-2">
                  <Mic className="h-4 w-4" aria-hidden />
                  {t('nav.record')}
                </Button>
                <Link to="/assistant" className="text-sm font-medium text-primary hover:underline">
                  {t('onboarding.dashboardEmpty.ask')}
                </Link>
              </div>
            </div>
          )}

          {/* Budget alerts (80% / 100% of a monthly limit) */}
          <DashboardBudgetAlert year={selectedYear} month={selectedMonth} />

          {/* Phones and small tablets: one compact card */}
          {analytics && (
            <div className="mb-6 md:hidden" data-testid="month-summary">
              <MonthSummaryCard
                expense={{ amount: analytics.totalExpenses, previous: previous?.expenses }}
                income={{ amount: analytics.totalIncome, previous: previous?.income }}
                net={{ amount: analytics.netIncome, previous: previousNet }}
                basis={basis}
                currency={currencyCode}
              />
            </div>
          )}

          {/* Larger screens: a card per figure */}
          <div className="mb-6 hidden gap-5 md:grid md:grid-cols-3" data-testid="month-summary">
            {summaries.map((summary) => (
              <TransactionSummary
                key={summary.id}
                title={summary.title}
                amount={summary.amount}
                previous={summary.previous}
                basis={basis}
                currency={summary.currency}
                metricType={summary.id === 1 ? 'expense' : summary.id === 2 ? 'income' : 'net'}
              />
            ))}
          </div>

          {/*
            Wide screens: recent transactions with the trend under them, and the categories beside both.
            Narrower ones: recent transactions, then the two charts.
          */}
          <div className="mb-6 grid grid-cols-1 gap-4 sm:gap-6 lg:grid-cols-2 xl:grid-cols-3 xl:grid-rows-[auto_1fr] xl:items-start">
            {/* What was just recorded, right under the month's totals */}
            <div className="min-w-0 lg:col-span-2">
              <RecentTransactions refreshKey={savedAt} onChanged={() => execute(loadAnalytics).catch(() => undefined)} />
            </div>

            {analytics && (
              <>
                <CategoryBreakdownCard
                  year={selectedYear}
                  month={selectedMonth}
                  categories={analytics.categoryBreakdown}
                  totalExpenses={analytics.totalExpenses}
                  currency={currencyCode}
                  className="min-w-0 xl:col-start-3 xl:row-span-2 xl:row-start-1"
                />
                <TrendCard
                  year={selectedYear}
                  month={selectedMonth}
                  currency={currencyCode}
                  refreshKey={savedAt}
                  className="min-w-0 xl:col-span-2"
                />
              </>
            )}
          </div>
          </div>
    );
  };

  return (
    <PageWrapper>
      <div>
        {/* Title and month on one block; the subtitle is left out on phones, where space is short */}
        <PageHeader
          title={t('dashboard')}
          description={t('dashboardSummary.subtitle')}
          className="mb-5 gap-3"
          actions={
            <MonthSelector
              selectedYear={selectedYear}
              selectedMonth={selectedMonth}
              onMonthChange={handleMonthChange}
            />
          }
        />

        {/* Recording is the main job: always the first thing under the title */}
        <CaptureBar />

        {/* The header and month picker stay put; only the figures below reload. */}
        {renderBody()}
      </div>
    </PageWrapper>
  );
};

export default DashboardPage;