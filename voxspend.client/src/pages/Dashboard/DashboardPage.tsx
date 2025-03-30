import TransactionSummary from "../../components/dashboard/TransactionSummary";
import TransactionChart from "../../components/dashboard/TransactionChart";
import RecentTransactions from "../../components/dashboard/RecentTransactions";
import MainLayout from "../../components/layout/MainLayout";

const DashboardPage = () => {
  // Dummy data for Transaction summaries
  const summaries = [
    {
      id: 1,
      title: "Total Transactions",
      amount: 4250,
      change: -12,
      period: "last month",
    },
    {
      id: 2,
      title: "Monthly Budget",
      amount: 5000,
      change: 5,
      period: "last month",
    },
    { id: 3, title: "Savings", amount: 12500, change: 8, period: "last month" },
  ];

  return (
    <MainLayout>
      <div>
        <div className="mb-6">
          <h1 className="text-2xl font-semibold text-gray-900">Dashboard</h1>
          <p className="mt-1 text-sm text-gray-500">
            Welcome back! Here's an overview of your finances.
          </p>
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
          <TransactionChart type="line" title="Transaction Trends (Last 6 Months)" />
          <TransactionChart type="bar" title="Income vs Transactions (Last 6 Months)" />
        </div>

        {/* Recent Transactions */}
        <div className="mb-6">
          <RecentTransactions />
        </div>
      </div>
    </MainLayout>
  );
};

export default DashboardPage;
