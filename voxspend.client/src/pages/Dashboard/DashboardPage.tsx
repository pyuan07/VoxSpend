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
          <div className="flex justify-between items-center mb-4">
            <div>
              <h1 className="text-2xl font-semibold text-foreground">{t('dashboard')}</h1>
              <p className="mt-1 text-sm text-muted-foreground">
                {analytics && `${analytics.period}`}
              </p>
            </div>
            <ExportTransactions />
          </div>
          
          {/* Month Selector */}
          <div className="flex justify-between items-center">
            <MonthSelector
              selectedYear={selectedYear}
              selectedMonth={selectedMonth}
              onMonthChange={handleMonthChange}
            />
          </div>
        </div>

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