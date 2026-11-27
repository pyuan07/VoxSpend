import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import TransactionSummary from "../../components/dashboard/TransactionSummary";
import TransactionChart from "../../components/dashboard/TransactionChart";
import { ExportTransactions } from "../../components/dashboard/ExportTransactions";
import MonthSelector from "../../components/dashboard/MonthSelector";
import { PageWrapper } from "../../components/common";
import { analyticsService, DashboardAnalytics } from "../../services/api/analyticsService";
import { useAsyncOperation } from "../../hooks/useAsyncOperation";
import { CurrencyCode, CurrencyCodeType } from "@/types";
import { PageHeader } from "@/components/ui/page-header";
import { DashboardBudgetAlert } from "@/components/budgets/BudgetAlert";
import { Link } from "react-router-dom";
import { Mic } from "lucide-react";

const DashboardPage = () => {
  const { t } = useTranslation();
  const { data: analytics, loading, error, execute, retry } = useAsyncOperation<DashboardAnalytics>({
    initialLoading: true,
  });

  // Current month/year state
  const currentDate = new Date();
  const [selectedYear, setSelectedYear] = useState(currentDate.getFullYear());
  const [selectedMonth, setSelectedMonth] = useState(currentDate.getMonth() + 1);

  const loadAnalytics = async () => {
    // Get monthly analytics for selected month
    return analyticsService.getMonthlyAnalytics(selectedYear, selectedMonth);
  };

  const handleRetry = () => retry(loadAnalytics);

  const handleMonthChange = (year: number, month: number) => {
    setSelectedYear(year);
    setSelectedMonth(month);
  };

  useEffect(() => {
    execute(loadAnalytics);
  }, [execute, selectedYear, selectedMonth]);

  const currencyCode = analytics?.currency as CurrencyCodeType || CurrencyCode.USD;
  const isCurrentMonth = selectedYear === currentDate.getFullYear() && selectedMonth === currentDate.getMonth() + 1;
  const nothingThisMonth = !!analytics && analytics.totalExpenses === 0 && analytics.totalIncome === 0;
  
  const summaries = analytics ? [
    {
      id: 1,
      title: t('totalExpense'),
      amount: analytics.totalExpenses,
      change: analytics.percentageChange,
      period: "from previous month",
      currency: currencyCode,
    },
    {
      id: 2,
      title: t('totalIncome'), 
      amount: analytics.totalIncome,
      change: analytics.incomePercentageChange,
      period: "from previous month",
      currency: currencyCode,
    },
    {
      id: 3, 
      title: t('net') + " " + t('income'), 
      amount: analytics.netIncome,
      change: analytics.netIncomePercentageChange,
      period: "from previous month",
      currency: currencyCode,
    },
  ] : [];

  return (
    <PageWrapper 
      loading={loading}
      error={error}
      onRetry={handleRetry}
      loadingMessage={`${t('loading')} dashboard analytics...`}
    >
      <div>
        <div className="mb-6">
          <PageHeader
            title={t('dashboard')}
            description={analytics?.period}
            actions={<ExportTransactions />}
            className="mb-4"
          />
          
          {/* Month Selector */}
          <div className="flex justify-between items-center">
            <MonthSelector
              selectedYear={selectedYear}
              selectedMonth={selectedMonth}
              onMonthChange={handleMonthChange}
            />
          </div>
        </div>

        {/* Getting started: nothing recorded yet this month */}
        {isCurrentMonth && nothingThisMonth && (
          <div className="mb-6 flex flex-col gap-3 rounded-xl border border-primary/30 bg-primary/5 p-5 sm:flex-row sm:items-center">
            <Mic className="h-8 w-8 shrink-0 text-primary" aria-hidden />
            <div className="flex-1">
              <h2 className="font-semibold text-foreground">{t('onboarding.dashboardEmpty.title')}</h2>
              <p className="text-sm text-muted-foreground">{t('onboarding.dashboardEmpty.description')}</p>
            </div>
            <Link to="/assistant" className="text-sm font-medium text-primary hover:underline">
              {t('onboarding.dashboardEmpty.ask')}
            </Link>
          </div>
        )}

        {/* Budget alerts (80% / 100% of a monthly limit) */}
        <DashboardBudgetAlert year={selectedYear} month={selectedMonth} />

        {/* Transaction Summaries */}
        <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3 mb-6">
          {summaries.map((summary) => (
            <TransactionSummary
              key={summary.id}
              title={summary.title}
              amount={summary.amount}
              change={summary.change}
              period={summary.period}
              currency={summary.currency}
              metricType={summary.id === 1 ? 'expense' : summary.id === 2 ? 'income' : 'net'}
            />
          ))}
        </div>

        {/* Charts */}
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 mb-6">
          <TransactionChart 
            type="line" 
            title={`${t('trends')} - ${t(`months.${new Date(selectedYear, selectedMonth - 1).toLocaleDateString('en-US', { month: 'long' }).toLowerCase()}`)} ${selectedYear}`}
            data={analytics?.monthlyTrends}
            showIncome={true}
            currency={currencyCode}
          />
          <TransactionChart 
            type="doughnut" 
            title={`${t('expensesByCategory')} - ${t(`months.${new Date(selectedYear, selectedMonth - 1).toLocaleDateString('en-US', { month: 'long' }).toLowerCase()}`)} ${selectedYear}`}
            data={analytics?.categoryBreakdown}
            currency={currencyCode}
          />
        </div>

        {/* Expenses vs Income Bar Chart */}
        <div className="grid grid-cols-1 mb-6">
          <TransactionChart 
            type="bar" 
            title={`${t('incomeVsExpenses')} - ${t(`months.${new Date(selectedYear, selectedMonth - 1).toLocaleDateString('en-US', { month: 'long' }).toLowerCase()}`)} ${selectedYear}`}
            data={analytics?.monthlyTrends}
            showIncome={true}
            currency={currencyCode}
          />
        </div>
      </div>
    </PageWrapper>
  );
};

export default DashboardPage;