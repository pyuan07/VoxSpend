import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  Title,
  Tooltip,
  Legend,
  BarElement,
  ArcElement,
} from "chart.js";
import { Line, Bar, Doughnut } from "react-chartjs-2";
import { MonthlySummary, CategorySummary } from "../../services/api/analyticsService";

ChartJS.register(
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  BarElement,
  ArcElement,
  Title,
  Tooltip,
  Legend
);

interface TransactionChartProps {
  type: "line" | "bar" | "doughnut";
  title: string;
  data?: MonthlySummary[] | CategorySummary[];
  showIncome?: boolean;
}

const TransactionChart = ({ type, title, data, showIncome = true }: TransactionChartProps) => {
  // Handle monthly trends data
  if (type === "line" || type === "bar") {
    const monthlyData = data as MonthlySummary[] || [];
    
    const labels = monthlyData.map(item => `${item.month.slice(0, 3)} ${item.year}`);
    
    const datasets = [
      {
        label: "Expenses",
        data: monthlyData.map(item => item.totalExpenses),
        borderColor: "rgb(239, 68, 68)",
        backgroundColor: "rgba(239, 68, 68, 0.5)",
        tension: 0.4,
      }
    ];

    if (showIncome) {
      datasets.push({
        label: "Income",
        data: monthlyData.map(item => item.totalIncome),
        borderColor: "rgb(34, 197, 94)",
        backgroundColor: "rgba(34, 197, 94, 0.5)",
        tension: 0.4,
      });
    }

    const chartData = { labels, datasets };

    const options = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          position: "top" as const,
        },
        title: {
          display: true,
          text: title,
        },
      },
      scales: {
        y: {
          beginAtZero: true,
          ticks: {
            callback: (value: any) => `$${value.toLocaleString()}`,
          },
        },
      },
    };

    return (
      <div className="bg-white p-6 rounded-lg shadow" style={{ height: '400px' }}>
        {type === "line" ? (
          <Line options={options} data={chartData} />
        ) : (
          <Bar options={options} data={chartData} />
        )}
      </div>
    );
  }

  // Handle category breakdown data (doughnut chart)
  if (type === "doughnut") {
    const categoryData = data as CategorySummary[] || [];
    
    const labels = categoryData.map(item => item.categoryName);
    const amounts = categoryData.map(item => item.totalAmount);
    const colors = categoryData.map(item => item.categoryColor || '#6B7280');

    const chartData = {
      labels,
      datasets: [
        {
          data: amounts,
          backgroundColor: colors,
          borderColor: colors.map(color => color + '80'),
          borderWidth: 2,
        },
      ],
    };

    const options = {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          position: "right" as const,
        },
        title: {
          display: true,
          text: title,
        },
        tooltip: {
          callbacks: {
            label: (context: any) => {
              const value = context.parsed;
              const total = amounts.reduce((sum, amount) => sum + amount, 0);
              const percentage = total > 0 ? ((value / total) * 100).toFixed(1) : '0';
              return `${context.label}: $${value.toLocaleString()} (${percentage}%)`;
            },
          },
        },
      },
    };

    return (
      <div className="bg-white p-6 rounded-lg shadow" style={{ height: '400px' }}>
        <Doughnut options={options} data={chartData} />
      </div>
    );
  }

  // Fallback for no data
  return (
    <div className="bg-white p-6 rounded-lg shadow flex items-center justify-center" style={{ height: '400px' }}>
      <div className="text-center text-gray-500">
        <p>No data available</p>
        <p className="text-sm">Add some transactions to see your spending analytics</p>
      </div>
    </div>
  );
};

export default TransactionChart;
