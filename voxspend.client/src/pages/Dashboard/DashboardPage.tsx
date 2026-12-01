import { useEffect, useState } from "react";
import { useQuickAddStore } from "@/stores/quickAddStore";
import { useTranslation } from "react-i18next";
import TransactionSummary from "../../components/dashboard/TransactionSummary";
import { DashboardCharts } from "../../components/dashboard/DashboardCharts";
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

  const loadAnalytics = async () => {
    // Get monthly analytics for selected month
    return analyticsService.getMonthlyAnalytics(selectedYear, selectedMonth);
  };

  const handleRetry = () => retry(loadAnalytics).catch(() => undefined);

  const handleMonthChange = (year: number, month: number) => {
    setSelectedYear(year);
    setSelectedMonth(month);
  };

  useEffect(() => {
    // The error is shown from `error`; don't leave the rejection unhandled
    execute(loadAnalytics).catch(() => undefined);
    // savedAt: refresh after a transaction is added from the bottom bar or header
  }, [execute, selectedYear, selectedMonth, savedAt]);

  const currencyCode = analytics?.currency as CurrencyCodeType || CurrencyCode.USD;
  const isCurrentMonth = selectedYear === currentDate.getFullYear() && selectedMonth === currentDate.getMonth() + 1;
  const nothingThisMonth = !!analytics && analytics.totalExpenses === 0 && analytics.totalIncome === 0;
  
  const summaries = analytics ? [
    {
      id: 1,
      title: t('totalExpense'),
      amount: analytics.totalExpenses,
      change: analytics.percentageChange,
      currency: currencyCode,
    },
    {
      id: 2,
      title: t('totalIncome'), 
      amount: analytics.totalIncome,
      change: analytics.incomePercentageChange,
      currency: currencyCode,
    },
    {
      id: 3, 
      title: t('dashboardSummary.netIncome'),
      amount: analytics.netIncome,
      change: analytics.netIncomePercentageChange,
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
            <div className="mb-6 md:hidden">
              <MonthSummaryCard
                expense={{ amount: analytics.totalExpenses, change: analytics.percentageChange }}
                income={{ amount: analytics.totalIncome, change: analytics.incomePercentageChange }}
                net={{ amount: analytics.netIncome, change: analytics.netIncomePercentageChange }}
                currency={currencyCode}
              />
            </div>
          )}

          {/* Larger screens: a card per figure */}
          <div className="mb-6 hidden gap-5 md:grid md:grid-cols-3">
            {summaries.map((summary) => (
              <TransactionSummary
                key={summary.id}
                title={summary.title}
                amount={summary.amount}
                change={summary.change}
                currency={summary.currency}
                metricType={summary.id === 1 ? 'expense' : summary.id === 2 ? 'income' : 'net'}
              />
            ))}
          </div>

          {/* Wide screens: recent transactions beside the charts instead of above them, so both fit without scrolling */}
          <div className="xl:grid xl:grid-cols-3 xl:items-start xl:gap-6">
            {/* What was just recorded, right under the month's totals */}
            <div className="xl:col-span-2">
              <RecentTransactions refreshKey={savedAt} onChanged={() => execute(loadAnalytics).catch(() => undefined)} />
            </div>

            {analytics && (
              <DashboardCharts
                year={selectedYear}
                month={selectedMonth}
                categories={analytics.categoryBreakdown}
                totalExpenses={analytics.totalExpenses}
                currency={currencyCode}
                refreshKey={savedAt}
                className="xl:grid-cols-1"
              />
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
          description={<span className="hidden sm:inline">{t('dashboardSummary.subtitle')}</span>}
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