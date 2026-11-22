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

  // Get the income/expense report for a period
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


  // Export transactions to CSV
  exportToCsv: async (params: ExportParams = {}): Promise<void> => {
    const urlParams = new URLSearchParams();
    
    if (params.startDate) urlParams.append('startDate', params.startDate);
    if (params.endDate) urlParams.append('endDate', params.endDate);
    if (params.searchTerm) urlParams.append('searchTerm', params.searchTerm);
    if (params.categoryIds?.length) {
      params.categoryIds.forEach(id => urlParams.append('categoryIds', id.toString()));
    }

    // Create a separate axios instance for file downloads to bypass JSON processing
    const { useAuthStore } = await import("@/stores/authStore");
    const token = useAuthStore.getState().token;
    
    const response = await fetch(`${apiClient.defaults.baseURL}/transactions/export/csv?${urlParams.toString()}`, {
      method: 'GET',
      headers: {
        'Authorization': token ? `Bearer ${token}` : '',
      },
    });

    if (!response.ok) {
      const errorText = await response.text();
      throw new Error(`Export failed: ${response.statusText} - ${errorText}`);
    }

    // Create download
    const blob = await response.blob();
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `transactions_${new Date().toISOString().slice(0, 10)}.csv`;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
  },

  // Export transactions to Excel
  exportToExcel: async (params: ExportParams = {}): Promise<void> => {
    const urlParams = new URLSearchParams();
    
    if (params.startDate) urlParams.append('startDate', params.startDate);
    if (params.endDate) urlParams.append('endDate', params.endDate);
    if (params.searchTerm) urlParams.append('searchTerm', params.searchTerm);
    if (params.categoryIds?.length) {
      params.categoryIds.forEach(id => urlParams.append('categoryIds', id.toString()));
    }

    // Create a separate fetch request for file downloads to bypass JSON processing
    const { useAuthStore } = await import("@/stores/authStore");
    const token = useAuthStore.getState().token;
    
    const response = await fetch(`${apiClient.defaults.baseURL}/transactions/export/excel?${urlParams.toString()}`, {
      method: 'GET',
      headers: {
        'Authorization': token ? `Bearer ${token}` : '',
      },
    });

    if (!response.ok) {
      const errorText = await response.text();
      throw new Error(`Export failed: ${response.statusText} - ${errorText}`);
    }

    // Create download
    const blob = await response.blob();
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `transactions_${new Date().toISOString().slice(0, 10)}.xlsx`;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
  },
};