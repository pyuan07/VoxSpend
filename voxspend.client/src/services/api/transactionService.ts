import apiClient from "./apiClient";
import {
  Transaction,
  TransactionFilter,
  CreateTransactionRequest,
  UpdateTransactionRequest,
  TransactionSummary,
  PagedResponse,
} from "../../types";

export interface TransactionTotals {
  count: number;
  byCurrency: { currency: string; income: number; expense: number }[];
  /** One row per category and currency; merge them with `mergeCategoryTotals`. */
  topCategories?: {
    categoryId: number;
    name: string;
    color?: string | null;
    currency: string;
    type: "Expense" | "Income";
    total: number;
    count: number;
  }[];
}

/** A foreign-currency transaction that moved its account 1:1 (see /transactions/currency-review). */
export interface CurrencyMismatch {
  id: number;
  description: string;
  transactionDate: string;
  amount: number;
  currency: string;
  accountId: number;
  accountName: string;
  accountCurrency: string;
  appliedAmount: number;
  suggestedAccountAmount: number | null;
}

/** The type, account and tag filters, shared by the list and its totals. */
const appendCommonFilters = (params: URLSearchParams, filter: TransactionFilter) => {
  if (filter.type !== undefined) params.append("type", filter.type.toString());
  if (filter.accountId !== undefined) params.append("accountId", filter.accountId.toString());
  if (filter.tagId !== undefined) params.append("tagId", filter.tagId.toString());
};

const transactionService = {
  getCurrencyReview: async (): Promise<CurrencyMismatch[]> => {
    const response = await apiClient.get<CurrencyMismatch[]>("/transactions/currency-review");
    return response.data ?? [];
  },

  /** Converts the chosen transactions at their day's rate and corrects the balances; returns how many. */
  fixCurrencyReview: async (transactionIds: number[]): Promise<number> => {
    const response = await apiClient.post<{ fixed: number }>("/transactions/currency-review/fix", { transactionIds });
    return response.data?.fixed ?? 0;
  },

  /** Count and per-currency income/expense of everything the list filter matches (not just the loaded page). */
  getTotals: async (filter: TransactionFilter): Promise<TransactionTotals> => {
    const params = new URLSearchParams();
    if (filter.startDate) params.append("startDate", filter.startDate);
    if (filter.endDate) params.append("endDate", filter.endDate);
    (filter.categoryIds ?? []).forEach((id) => params.append("categoryIds", id.toString()));
    appendCommonFilters(params, filter);
    if (filter.searchTerm) params.append("searchTerm", filter.searchTerm);
    const response = await apiClient.get<TransactionTotals>(`/transactions/totals?${params}`);
    return response.data;
  },

  /**
   * Get Transactions with optional filtering
   * @param filter Optional filter parameters
   * @returns Promise with paginated Transactions data
   */
  getTransactions: async (
    filter?: TransactionFilter
  ): Promise<PagedResponse<Transaction>> => {
    // Use URLSearchParams for proper query string handling
    const searchParams = new URLSearchParams();

    if (filter) {
      if (filter.startDate) searchParams.append('startDate', filter.startDate);
      if (filter.endDate) searchParams.append('endDate', filter.endDate);
      
      // Handle multiple category IDs
      if (filter.categoryIds && filter.categoryIds.length > 0) {
        // Add each categoryId as a separate parameter with the same name
        filter.categoryIds.forEach(id => {
          searchParams.append('categoryIds', id.toString());
        });
      } else if (filter.categoryId !== undefined) {
        // For backward compatibility
        searchParams.append('categoryIds', filter.categoryId.toString());
      }

      appendCommonFilters(searchParams, filter);
      if (filter.currency) searchParams.append('currency', filter.currency);
      if (filter.minAmount !== undefined) searchParams.append('minAmount', filter.minAmount.toString());
      if (filter.maxAmount !== undefined) searchParams.append('maxAmount', filter.maxAmount.toString());
      if (filter.searchTerm) searchParams.append('searchTerm', filter.searchTerm);
      if (filter.sortBy) searchParams.append('sortBy', filter.sortBy);
      if (filter.sortDescending !== undefined) searchParams.append('sortDescending', filter.sortDescending.toString());
      if (filter.pageNumber) searchParams.append('page', filter.pageNumber.toString());
      if (filter.pageSize) searchParams.append('pageSize', filter.pageSize.toString());
    }

    const response = await apiClient.get<PagedResponse<Transaction>>(
      "/transactions", 
      { params: searchParams }
    );
    
    return response.data || {
      items: [],
      pagination: {
        currentPage: 1,
        totalPages: 0,
        pageSize: 10,
        totalCount: 0,
        hasNext: false,
        hasPrevious: false,
      },
    };
  },

  /**
   * Get Transaction by ID
   * @param id Transaction ID
   * @returns Promise with Transaction data
   */
  getTransactionById: async (id: number): Promise<Transaction> => {
    const response = await apiClient.get<Transaction>(`/transactions/${id}`);
    return response.data;
  },

  /**
   * Create a new Transaction
   * @param transaction Transaction data to create
   * @returns Promise with created Transaction
   */
  createTransaction: async (
    transaction: CreateTransactionRequest
  ): Promise<Transaction> => {
    const response = await apiClient.post<Transaction>("/transactions",transaction);
    return response.data;
  },

  /**
   * Create multiple transactions in a batch operation
   * @param transactions Array of transaction data to create
   * @returns Promise with created Transactions
   */
  createTransactionBatch: async (
    transactions: CreateTransactionRequest[]
  ): Promise<Transaction[]> => {
    const response = await apiClient.post<Transaction[]>("/transactions/batch", transactions);
    return response.data;
  },

  /**
   * Update an existing Transaction
   * @param id Transaction ID to update
   * @param transaction Updated Transaction data
   * @returns Promise with updated Transaction
   */
  updateTransaction: async (
    id: number,
    transaction: UpdateTransactionRequest
  ): Promise<Transaction> => {
    const response = await apiClient.put<Transaction>(`/transactions/${id}`,transaction);
    return response.data;
  },

  /**
   * Delete an Transaction by ID
   * @param id Transaction ID to delete
   * @returns Promise
   */
  deleteTransaction: async (id: number): Promise<void> => {
    await apiClient.delete(`/transactions/${id}`);
  },

  /**
   * Get Transaction summary statistics
   * @param startDate Start date for summary
   * @param endDate End date for summary
   * @param groupBy How to group the data (e.g., 'category', 'day', 'month')
   * @returns Promise with summary data
   */
  getTransactionSummary: async (
    startDate: string,
    endDate: string,
    groupBy: string = "category"
  ): Promise<TransactionSummary> => {
    const response = await apiClient.get<TransactionSummary>(
      "/transactions/summary",
      {
        params: { startDate, endDate, groupBy },
      }
    );
    return response.data;
  },
};

export default transactionService;
