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
import { useTranslation } from "react-i18next";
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

const backgroundColorPlugin = {
  id: 'backgroundColor',
  beforeDraw: (chart: any) => {
    const { ctx } = chart;
    ctx.save();
    ctx.globalCompositeOperation = 'destination-over';
    
    const isDarkMode = document.documentElement.classList.contains('dark');
    const computedStyle = getComputedStyle(document.documentElement);
    
    let backgroundColor;
    if (isDarkMode) {
      const cardColor = computedStyle.getPropertyValue('--card').trim();
      backgroundColor = cardColor ? `hsl(${cardColor})` : '#1f2937';
    } else {
      backgroundColor = '#ffffff';
    }
    
    ctx.fillStyle = backgroundColor;
    ctx.fillRect(0, 0, chart.width, chart.height);
    ctx.restore();
  },
};

ChartJS.register(backgroundColorPlugin);

interface TransactionChartProps {
  type: "line" | "bar" | "doughnut";
  title: string;
  data?: MonthlySummary[] | CategorySummary[];
  showIncome?: boolean;
}

const TransactionChart = ({ type, title, data, showIncome = true }: TransactionChartProps) => {
  const { t } = useTranslation();
  
  const getThemeColors = () => {
    const computedStyle = getComputedStyle(document.documentElement);
    return {
      foreground: `hsl(${computedStyle.getPropertyValue('--foreground').trim()})`,
      mutedForeground: `hsl(${computedStyle.getPropertyValue('--muted-foreground').trim()})`,
      border: `hsl(${computedStyle.getPropertyValue('--border').trim()})`,
      popover: `hsl(${computedStyle.getPropertyValue('--popover').trim()})`,
    };
  };

  const createLineBarOptions = (chartTitle: string) => {
    const themeColors = getThemeColors();
    return {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          position: "top" as const,
          labels: { color: themeColors.foreground },
        },
        title: {
          display: true,
          text: chartTitle,
          color: themeColors.foreground,
        },
      },
      scales: {
        x: {
          ticks: { color: themeColors.mutedForeground },
          grid: { color: themeColors.border, drawBorder: true },
        },
        y: {
          beginAtZero: true,
          ticks: {
            callback: (value: any) => `$${value.toLocaleString()}`,
            color: themeColors.mutedForeground,
          },
          grid: { color: themeColors.border, drawBorder: true },
        },
      },
    };
  };

  const createDatasets = (expenses: number[], income?: number[]) => {
    const datasets = [
      {
        label: t('expense'),
        data: expenses,
        borderColor: "#ef4444",
        backgroundColor: "rgba(239, 68, 68, 0.3)",
        tension: 0.4,
      }
    ];

    if (showIncome && income) {
      datasets.push({
        label: t('income'),
        data: income,
        borderColor: "#22c55e",
        backgroundColor: "rgba(34, 197, 94, 0.3)",
        tension: 0.4,
      });
    }

    return datasets;
  };

  const renderChart = (chartData: any, options: any) => (
    <div className="bg-card border border-border p-6 rounded-lg shadow" style={{ height: '400px' }}>
      <div className="w-full h-full bg-card rounded">
        {type === "line" ? (
          <Line options={options} data={chartData} />
        ) : type === "bar" ? (
          <Bar options={options} data={chartData} />
        ) : (
          <Doughnut options={options} data={chartData} />
        )}
      </div>
    </div>
  );

  if (type === "line" || type === "bar") {
    const monthlyData = data as MonthlySummary[] || [];
    
    if (!monthlyData || monthlyData.length === 0) {
      const sampleData = [
        { month: 'Jan', year: '2024', totalExpenses: 1500, totalIncome: 2000 },
        { month: 'Feb', year: '2024', totalExpenses: 1200, totalIncome: 2200 },
        { month: 'Mar', year: '2024', totalExpenses: 1800, totalIncome: 2100 }
      ];
      
      const labels = sampleData.map(item => `${item.month} ${item.year}`);
      const datasets = createDatasets(
        sampleData.map(item => item.totalExpenses),
        sampleData.map(item => item.totalIncome)
      );
      
      const chartData = { labels, datasets };
      const options = createLineBarOptions(title + ' (Sample Data)');
      
      return renderChart(chartData, options);
    }
    
    const labels = monthlyData.map(item => `${item.month.slice(0, 3)} ${item.year}`);
    const datasets = createDatasets(
      monthlyData.map(item => item.totalExpenses),
      monthlyData.map(item => item.totalIncome)
    );
    
    const chartData = { labels, datasets };
    const options = createLineBarOptions(title);
    
    return renderChart(chartData, options);
  }

  if (type === "doughnut") {
    const categoryData = data as CategorySummary[] || [];
    
    const createDoughnutOptions = (chartTitle: string, amounts: number[]) => {
      const themeColors = getThemeColors();
      return {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: {
            position: "right" as const,
            labels: { color: themeColors.foreground },
          },
          title: {
            display: true,
            text: chartTitle,
            color: themeColors.foreground,
          },
          tooltip: {
            titleColor: themeColors.foreground,
            bodyColor: themeColors.foreground,
            backgroundColor: themeColors.popover,
            borderColor: themeColors.border,
            borderWidth: 1,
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
    };
    
    if (!categoryData || categoryData.length === 0) {
      const sampleData = [
        { categoryName: 'Food', totalAmount: 800, categoryColor: '#ef4444' },
        { categoryName: 'Transport', totalAmount: 400, categoryColor: '#3b82f6' },
        { categoryName: 'Shopping', totalAmount: 600, categoryColor: '#10b981' },
        { categoryName: 'Entertainment', totalAmount: 300, categoryColor: '#f59e0b' }
      ];
      
      const labels = sampleData.map(item => item.categoryName);
      const amounts = sampleData.map(item => item.totalAmount);
      const colors = sampleData.map(item => item.categoryColor);

      const chartData = {
        labels,
        datasets: [{
          data: amounts,
          backgroundColor: colors,
          borderColor: colors.map(color => color + '80'),
          borderWidth: 2,
        }],
      };

      const options = createDoughnutOptions(title + ' (Sample Data)', amounts);
      return renderChart(chartData, options);
    }
    
    const labels = categoryData.map(item => item.categoryName);
    const amounts = categoryData.map(item => item.totalAmount);
    const colors = categoryData.map(item => item.categoryColor || '#6B7280');

    const chartData = {
      labels,
      datasets: [{
        data: amounts,
        backgroundColor: colors,
        borderColor: colors.map(color => color + '80'),
        borderWidth: 2,
      }],
    };

    const options = createDoughnutOptions(title, amounts);
    return renderChart(chartData, options);
  }

  return (
    <div className="bg-card border border-border p-6 rounded-lg shadow flex items-center justify-center" style={{ height: '400px' }}>
      <div className="text-center text-muted-foreground">
        <p>No data available</p>
        <p className="text-sm">Add some transactions to see your spending analytics</p>
      </div>
    </div>
  );
};

export default TransactionChart;