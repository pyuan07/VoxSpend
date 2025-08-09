import apiClient from './apiClient';

export interface DashboardAnalytics {
  totalExpenses: number;
  totalIncome: number;
  netIncome: number;
  transactionCount: number;
  percentageChange: number;
  period: string;
  monthlyTrends: MonthlySummary[];
  categoryBreakdown: CategorySummary[];
  recentTransactions: any[];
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
    return response.data.data;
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

    const response = await apiClient.get(`/transactions/export/csv?${urlParams.toString()}`, {
      responseType: 'blob',
    });

    // Create download
    const blob = new Blob([response.data], { type: 'text/csv' });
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

    const response = await apiClient.get(`/transactions/export/excel?${urlParams.toString()}`, {
      responseType: 'blob',
    });

    // Create download
    const blob = new Blob([response.data], { 
      type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' 
    });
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