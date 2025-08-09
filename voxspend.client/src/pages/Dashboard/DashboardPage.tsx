import { useEffect, useState } from "react";
import TransactionSummary from "../../components/dashboard/TransactionSummary";
import TransactionChart from "../../components/dashboard/TransactionChart";
import RecentTransactions from "../../components/dashboard/RecentTransactions";
import { ExportTransactions } from "../../components/dashboard/ExportTransactions";
import MainLayout from "../../components/layout/MainLayout";
import { analyticsService, DashboardAnalytics } from "../../services/api/analyticsService";
import { Loader2Icon } from "lucide-react";

const DashboardPage = () => {
  const [analytics, setAnalytics] = useState<DashboardAnalytics | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const loadAnalytics = async () => {
      try {
        setLoading(true);
        setError(null);
        
        // Get analytics for last 6 months
        const sixMonthsAgo = new Date();
        sixMonthsAgo.setMonth(sixMonthsAgo.getMonth() - 6);
        
        const today = new Date();
        const data = await analyticsService.getDashboardAnalytics(
          sixMonthsAgo.toISOString().split('T')[0],
          today.toISOString().split('T')[0]
        );
        
        setAnalytics(data);
      } catch (err) {
        console.error('Failed to load analytics:', err);
        setError('Failed to load dashboard data');
      } finally {
        setLoading(false);
      }
    };

    loadAnalytics();
  }, []);

  if (loading) {
    return (
      <MainLayout>
        <div className="flex items-center justify-center min-h-64">
          <div className="text-center">
            <Loader2Icon className="h-8 w-8 animate-spin mx-auto mb-4 text-blue-600" />
            <p className="text-gray-500">Loading dashboard analytics...</p>
          </div>
        </div>
      </MainLayout>
    );
  }

  if (error) {
    return (
      <MainLayout>
        <div className="flex items-center justify-center min-h-64">
          <div className="text-center">
            <p className="text-red-600 mb-4">{error}</p>
            <button 
              onClick={() => window.location.reload()} 
              className="px-4 py-2 bg-blue-600 text-white rounded hover:bg-blue-700"
            >
              Retry
            </button>
          </div>
        </div>
      </MainLayout>
    );
  }

  const summaries = analytics ? [
    {
      id: 1,
      title: "Total Expenses",
      amount: analytics.totalExpenses,
      change: analytics.percentageChange,
      period: "from previous period",
    },
    {
      id: 2,
      title: "Total Income", 
      amount: analytics.totalIncome,
      change: 0, // You can calculate income change similar to expenses if needed
      period: "current period",
    },
    {
      id: 3, 
      title: "Net Income", 
      amount: analytics.netIncome,
      change: 0, // Calculate net change if needed
      period: "current period",
    },
  ] : [];

  return (
    <MainLayout>
      <div>
        <div className="mb-6 flex justify-between items-center">
          <div>
            <h1 className="text-2xl font-semibold text-gray-900">Dashboard</h1>
            <p className="mt-1 text-sm text-gray-500">
              {analytics ? `${analytics.period} • ${analytics.transactionCount} transactions` : "Welcome back! Here's an overview of your finances."}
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
            title="Spending Trends (Last 6 Months)"
            data={analytics?.monthlyTrends}
            showIncome={true}
          />
          <TransactionChart 
            type="doughnut" 
            title="Spending by Category"
            data={analytics?.categoryBreakdown}
          />
        </div>

        {/* Expenses vs Income Bar Chart */}
        <div className="grid grid-cols-1 mb-6">
          <TransactionChart 
            type="bar" 
            title="Monthly Income vs Expenses"
            data={analytics?.monthlyTrends}
            showIncome={true}
          />
        </div>

        {/* Recent Transactions */}
        <div className="mb-6">
          <RecentTransactions transactions={analytics?.recentTransactions} />
        </div>
      </div>
    </MainLayout>
  );
};

export default DashboardPage;
