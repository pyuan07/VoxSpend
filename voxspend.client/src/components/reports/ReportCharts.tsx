import { useMemo } from "react";
import { useTranslation } from "react-i18next";
import {
  ArcElement,
  BarElement,
  CategoryScale,
  Chart as ChartJS,
  ChartData,
  ChartOptions,
  Legend,
  LinearScale,
  Tooltip,
} from "chart.js";
import { Bar, Doughnut } from "react-chartjs-2";
import { CategorySummary, ReportMonth } from "@/services/api/analyticsService";
import { formatCurrency } from "@/lib/formatters";
import { CurrencyCodeType } from "@/types";
import { FALLBACK_CATEGORY_COLOR, useCategoryName, useChartColors } from "./hooks";

ChartJS.register(ArcElement, BarElement, CategoryScale, LinearScale, Tooltip, Legend);

interface ExpenseCategoryChartProps {
  categories: CategorySummary[];
  totalExpenses: number;
  currency: CurrencyCodeType;
}

/** Doughnut of expenses by category, with the period's total in the middle. */
export const ExpenseCategoryChart = ({ categories, totalExpenses, currency }: ExpenseCategoryChartProps) => {
  const { t } = useTranslation();
  const colors = useChartColors();
  const categoryName = useCategoryName();

  const data = useMemo<ChartData<"doughnut">>(
    () => ({
      labels: categories.map((c) => categoryName(c.categoryName)),
      datasets: [
        {
          data: categories.map((c) => c.totalAmount),
          backgroundColor: categories.map((c) => c.categoryColor || FALLBACK_CATEGORY_COLOR),
          borderColor: colors.card,
          borderWidth: 2,
          hoverOffset: 6,
        },
      ],
    }),
    [categories, categoryName, colors.card]
  );

  const options = useMemo<ChartOptions<"doughnut">>(
    () => ({
      responsive: true,
      maintainAspectRatio: false,
      cutout: "68%",
      plugins: {
        legend: { display: false },
        tooltip: {
          callbacks: {
            label: (context) => {
              const category = categories[context.dataIndex];
              return ` ${formatCurrency(category.totalAmount, currency)} (${category.percentage.toFixed(1)}%)`;
            },
          },
        },
      },
    }),
    [categories, currency]
  );

  return (
    <div className="relative mx-auto h-56 w-full max-w-xs sm:h-64">
      <Doughnut data={data} options={options} aria-label={t("reports.expenseByCategory")} role="img" />
      <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center text-center">
        <span className="text-xs text-muted-foreground">{t("reports.expenses")}</span>
        <span className="max-w-[60%] truncate text-lg font-semibold tabular-nums text-foreground">
          {formatCurrency(totalExpenses, currency)}
        </span>
      </div>
    </div>
  );
};

interface MonthlyBarChartProps {
  months: ReportMonth[];
  currency: CurrencyCodeType;
}

/** Grouped income vs expense bars, one group per calendar month. */
export const MonthlyBarChart = ({ months, currency }: MonthlyBarChartProps) => {
  const { t, i18n } = useTranslation();
  const colors = useChartColors();

  const labels = useMemo(() => {
    const spansYears = months.length > 0 && months[0].year !== months[months.length - 1].year;
    const formatter = new Intl.DateTimeFormat(i18n.language, {
      month: "short",
      ...(spansYears ? { year: "2-digit" } : {}),
    });
    return months.map((m) => formatter.format(new Date(m.year, m.month - 1, 1)));
  }, [months, i18n.language]);

  const data = useMemo<ChartData<"bar">>(
    () => ({
      labels,
      datasets: [
        {
          label: t("reports.income"),
          data: months.map((m) => m.totalIncome),
          backgroundColor: colors.income,
          borderRadius: 4,
          maxBarThickness: 28,
        },
        {
          label: t("reports.expenses"),
          data: months.map((m) => m.totalExpenses),
          backgroundColor: colors.expense,
          borderRadius: 4,
          maxBarThickness: 28,
        },
      ],
    }),
    [labels, months, colors.income, colors.expense, t]
  );

  const options = useMemo<ChartOptions<"bar">>(() => {
    const compact = new Intl.NumberFormat(i18n.language, { notation: "compact", maximumFractionDigits: 1 });
    return {
      responsive: true,
      maintainAspectRatio: false,
      interaction: { mode: "index", intersect: false },
      plugins: {
        legend: {
          position: "bottom",
          labels: { color: colors.foreground, boxWidth: 12, boxHeight: 12, useBorderRadius: true, borderRadius: 3 },
        },
        tooltip: {
          callbacks: {
            label: (context) => ` ${context.dataset.label}: ${formatCurrency(context.parsed.y ?? 0, currency)}`,
          },
        },
      },
      scales: {
        x: {
          grid: { display: false },
          border: { color: colors.border },
          ticks: { color: colors.mutedForeground, maxRotation: 0, autoSkipPadding: 8 },
        },
        y: {
          beginAtZero: true,
          grid: { color: colors.border },
          border: { display: false },
          ticks: { color: colors.mutedForeground, callback: (value) => compact.format(Number(value)) },
        },
      },
    };
  }, [colors.foreground, colors.border, colors.mutedForeground, currency, i18n.language]);

  return (
    <div className="h-64 w-full sm:h-72">
      <Bar data={data} options={options} aria-label={t("reports.monthlyIncomeVsExpense")} role="img" />
      <table className="sr-only">
        <caption>{t("reports.monthlyIncomeVsExpense")}</caption>
        <thead>
          <tr>
            <th scope="col">{t("ux.month")}</th>
            <th scope="col">{t("reports.income")}</th>
            <th scope="col">{t("reports.expenses")}</th>
          </tr>
        </thead>
        <tbody>
          {months.map((m, index) => (
            <tr key={`${m.year}-${m.month}`}>
              <th scope="row">{labels[index]}</th>
              <td>{formatCurrency(m.totalIncome, currency)}</td>
              <td>{formatCurrency(m.totalExpenses, currency)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
};
