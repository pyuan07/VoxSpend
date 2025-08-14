import { useEffect } from "react";
import { useTranslation } from "react-i18next";
import TransactionSummary from "../../components/dashboard/TransactionSummary";
import TransactionChart from "../../components/dashboard/TransactionChart";
import RecentTransactions from "../../components/dashboard/RecentTransactions";
import { ExportTransactions } from "../../components/dashboard/ExportTransactions";
import { PageWrapper } from "../../components/common";
import { analyticsService, DashboardAnalytics } from "../../services/api/analyticsService";
import { useAsyncOperation } from "../../hooks/useAsyncOperation";

const DashboardPage = () => {
  const { t } = useTranslation();
  const { data: analytics, loading, error, execute, retry } = useAsyncOperation<DashboardAnalytics>({
    initialLoading: true,
  });

  const loadAnalytics = async () => {
    // Get analytics for last 6 months
    const sixMonthsAgo = new Date();
    sixMonthsAgo.setMonth(sixMonthsAgo.getMonth() - 6);
    
    const today = new Date();
    return analyticsService.getDashboardAnalytics(
      sixMonthsAgo.toISOString().split('T')[0],
      today.toISOString().split('T')[0]
    );
  };

  const handleRetry = () => retry(loadAnalytics);

  useEffect(() => {
    execute(loadAnalytics);
  }, [execute]);

  const summaries = analytics ? [
    {
      id: 1,
      title: t('totalExpense'),
      amount: analytics.totalExpenses,
      change: analytics.percentageChange,
      period: "from previous period",
    },
    {
      id: 2,
      title: t('totalIncome'), 
      amount: analytics.totalIncome,
      change: 0, // You can calculate income change similar to expenses if needed
      period: "current period",
    },
    {
      id: 3, 
      title: t('net') + " " + t('income'), 
      amount: analytics.netIncome,
      change: 0, // Calculate net change if needed
      period: "current period",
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
        <div className="mb-6 flex justify-between items-center">
          <div>
            <h1 className="text-2xl font-semibold text-foreground">{t('dashboard')}</h1>
            <p className="mt-1 text-sm text-muted-foreground">
              {analytics ? `${analytics.period} • ${analytics.transactionCount} ${t('transactions')}` : "Welcome back! Here's an overview of your finances."}
            </p>
          </div>
          <ExportTransactions />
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
            />
          ))}
        </div>

        {/* Charts */}
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 mb-6">
          <TransactionChart 
            type="line" 
            title={t('monthlyTrend')}
            data={analytics?.monthlyTrends}
            showIncome={true}
          />
          <TransactionChart 
            type="doughnut" 
            title={t('expensesByCategory')}
            data={analytics?.categoryBreakdown}
          />
        </div>

        {/* Expenses vs Income Bar Chart */}
        <div className="grid grid-cols-1 mb-6">
          <TransactionChart 
            type="bar" 
            title={t('monthlyIncomeVsExpenses')}
            data={analytics?.monthlyTrends}
            showIncome={true}
          />
        </div>

        {/* Recent Transactions */}
        <div className="mb-6">
          <RecentTransactions transactions={analytics?.recentTransactions} />
        </div>
      </div>
    </PageWrapper>
  );
};

export default DashboardPage;