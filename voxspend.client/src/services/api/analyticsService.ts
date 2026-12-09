import apiClient from './apiClient';

export interface DashboardAnalytics {
  totalExpenses: number;
  totalIncome: number;
  netIncome: number;
  transactionCount: number;
  percentageChange: number; // Expense percentage change
  incomePercentageChange: number; // Income percentage change
  netIncomePercentageChange: number; // Net income percentage change
  period: string;
  monthlyTrends: MonthlySummary[];
  categoryBreakdown: CategorySummary[];
  currency: string; // User's default currency (all amounts are converted to this)
}

export interface MonthlySummary {
  month: string;
  year: number;
  totalExpenses: number;
  totalIncome: number;
  transactionCount: number;
}

export interface CategorySummary {
  categoryId: number;
  categoryName: string;
  categoryColor: string;
  totalAmount: number;
  transactionCount: number;
  percentage: number;
}

export interface ReportMonth {
  year: number;
  /** 1-12 */
  month: number;
  totalIncome: number;
  totalExpenses: number;
  transactionCount: number;
}

/** Income/expense report; all amounts are in `currency` (the user's default currency). */
export interface Report {
  startDate: string;
  endDate: string;
  timeZone: string;
  currency: string;
  totalIncome: number;
  totalExpenses: number;
  netIncome: number;
  transactionCount: number;
  months: ReportMonth[];
  expenseCategories: CategorySummary[];
}

export interface ReportParams {
  /** yyyy-MM-dd, inclusive, in the user's local calendar */
  startDate: string;
  /** yyyy-MM-dd, inclusive */
  endDate: string;
  accountId?: number;
  /** IANA time zone; defaults to the browser's */
  timeZone?: string;
}

export interface ExportParams {
  startDate?: string;
  endDate?: string;
  categoryIds?: number[];
  searchTerm?: string;
}

const EXPORT_FILES = {
  csv: { path: "csv", extension: "csv" },
  excel: { path: "excel", extension: "xlsx" },
} as const;

/** Query string of an export: the same filter the transaction list uses. */
const exportQuery = (params: ExportParams): string => {
  const query = new URLSearchParams();
  if (params.startDate) query.append("startDate", params.startDate);
  if (params.endDate) query.append("endDate", params.endDate);
  if (params.searchTerm) query.append("searchTerm", params.searchTerm);
  params.categoryIds?.forEach((id) => query.append("categoryIds", id.toString()));
  return query.toString();
};

/**
 * Downloads an export file. It uses fetch, not apiClient, because the response is a file rather
 * than an ApiResponse; so it renews an expired access token itself (single-flight, like apiClient)
 * and retries once, instead of failing after the user has been idle.
 */
async function downloadExport(kind: keyof typeof EXPORT_FILES, params: ExportParams): Promise<void> {
  const { path, extension } = EXPORT_FILES[kind];
  const { useAuthStore } = await import("@/stores/useAuthStore");
  const url = `${apiClient.defaults.baseURL}/transactions/export/${path}?${exportQuery(params)}`;
  const request = () => {
    const token = useAuthStore.getState().token;
    return fetch(url, { method: "GET", headers: token ? { Authorization: `Bearer ${token}` } : {} });
  };

  let response = await request();
  if (response.status === 401 && (await useAuthStore.getState().refreshTokens())) {
    response = await request();
  }

  if (!response.ok) {
    const errorText = await response.text();
    throw new Error(`Export failed: ${response.statusText} - ${errorText}`);
  }

  const blob = await response.blob();
  const href = window.URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = href;
  link.download = `transactions_${new Date().toISOString().slice(0, 10)}.${extension}`;
  document.body.appendChild(link);
  link.click();
  link.remove();
  window.URL.revokeObjectURL(href);
}

export const analyticsService = {
  // Get dashboard analytics
  getDashboardAnalytics: async (startDate?: string, endDate?: string): Promise<DashboardAnalytics> => {
    const params = new URLSearchParams();
    if (startDate) params.append('startDate', startDate);
    if (endDate) params.append('endDate', endDate);

    const response = await apiClient.get(`/transactions/analytics/dashboard?${params.toString()}`);
    return response.data;
  },

  // Get monthly dashboard analytics
  getMonthlyAnalytics: async (year: number, month: number): Promise<DashboardAnalytics> => {
    const params = new URLSearchParams();
    params.append('year', year.toString());
    params.append('month', month.toString());

    const response = await apiClient.get(`/transactions/analytics/monthly?${params.toString()}`);
    return response.data;
  },

  getReport: async ({ startDate, endDate, accountId, timeZone }: ReportParams): Promise<Report> => {
    const params = new URLSearchParams({
      startDate,
      endDate,
      timeZone: timeZone ?? Intl.DateTimeFormat().resolvedOptions().timeZone,
    });
    if (accountId !== undefined) params.append('accountId', accountId.toString());

    const response = await apiClient.get(`/transactions/analytics/report?${params.toString()}`);
    return response.data;
  },

  exportToCsv: (params: ExportParams = {}): Promise<void> => downloadExport("csv", params),

  exportToExcel: (params: ExportParams = {}): Promise<void> => downloadExport("excel", params),
};
