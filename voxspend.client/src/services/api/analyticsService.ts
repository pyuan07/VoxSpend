import apiClient from './apiClient';
import { getLocalDateString } from "@/lib/dateUtils";
import type { TransactionType } from "@/types";

export interface DashboardAnalytics {
  totalExpenses: number;
  totalIncome: number;
  netIncome: number;
  transactionCount: number;
  percentageChange: number; // Expense percentage change
  incomePercentageChange: number; // Income percentage change
  netIncomePercentageChange: number; // Net income percentage change
  /** The previous month's totals (its same days, when `comparedToSameDays`). Missing from an older API. */
  previousExpenses?: number;
  previousIncome?: number;
  comparedToSameDays?: boolean;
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

/** 1 unit of `currency` = `rate` units of the report currency on `date` (yyyy-MM-dd). */
export interface DayRate {
  date: string;
  currency: string;
  rate: number;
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
  type?: TransactionType;
  accountId?: number;
  tagId?: number;
  searchTerm?: string;
}

const EXPORT_FILES = {
  csv: { path: "csv", extension: "csv" },
} as const;

/** Query string of an export: the same filter the transaction list uses. */
const exportQuery = (params: ExportParams): string => {
  const query = new URLSearchParams();
  if (params.startDate) query.append("startDate", params.startDate);
  if (params.endDate) query.append("endDate", params.endDate);
  if (params.searchTerm) query.append("searchTerm", params.searchTerm);
  params.categoryIds?.forEach((id) => query.append("categoryIds", id.toString()));
  for (const key of ["type", "accountId", "tagId"] as const) {
    const value = params[key];
    if (value !== undefined) query.append(key, value.toString());
  }
  return query.toString();
};

/**
 * Downloads an export file via apiClient so auth headers and 401 token refresh retries
 * are shared with all other API calls. No timeout: a full export can take longer than
 * the default request timeout.
 */
async function downloadExport(kind: keyof typeof EXPORT_FILES, params: ExportParams): Promise<void> {
  const { path, extension } = EXPORT_FILES[kind];
  const query = exportQuery(params);
  const url = query ? `/transactions/export/${path}?${query}` : `/transactions/export/${path}`;
  const response = await apiClient.get<Blob>(url, { responseType: "blob", timeout: 0 });

  const href = window.URL.createObjectURL(response.data);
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
    // The user's own date: the server's (UTC) day can be another one, or even another month
    params.append('today', getLocalDateString(new Date()));

    const response = await apiClient.get(`/transactions/analytics/monthly?${params.toString()}`);
    return response.data;
  },

  /** Rates to the report currency for the days and foreign currencies the user has transactions in. */
  getDayRates: async (startDate: string, endDate: string): Promise<DayRate[]> => {
    const params = new URLSearchParams({ startDate, endDate });
    const response = await apiClient.get<DayRate[]>(`/transactions/analytics/day-rates?${params.toString()}`);
    return response.data ?? [];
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
};
