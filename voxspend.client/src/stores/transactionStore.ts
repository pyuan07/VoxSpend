import { create } from "zustand";
import TransactionService from "../services/api/transactionService";
import {
  Transaction,
  TransactionFilter,
  CreateTransactionRequest,
  UpdateTransactionRequest,
  TransactionSummary,
} from "../types";
import { getErrorMessage } from "@/lib/errors";

interface TransactionStore {
  transactions: Transaction[];
  selectedTransaction: Transaction | null;
  isLoading: boolean;
  error: string | null;
  filter: TransactionFilter;
  pagination: {
    totalCount: number;
    pageNumber: number;
    pageSize: number;
    totalPages: number;
  };
  summary: TransactionSummary | null;
  /** Pages shown in the list ("Load more" adds one); a refresh reloads all of them. */
  loadedPages: number;
  isLoadingMore: boolean;

  fetchTransactions: () => Promise<void>;
  /** Append the next page to the list. */
  loadMoreTransactions: () => Promise<void>;
  fetchTransaction: (id: number) => Promise<void>;
  createTransaction: (data: CreateTransactionRequest) => Promise<Transaction>;
  createTransactionBatch: (data: CreateTransactionRequest[]) => Promise<Transaction[]>;
  updateTransaction: (id: number, data: UpdateTransactionRequest) => Promise<Transaction>;
  deleteTransaction: (id: number) => Promise<void>;
  /** Take a row out of the list right away (pending delete with Undo); a refetch brings it back. */
  hideTransaction: (id: number) => void;
  setFilter: (filter: Partial<TransactionFilter>) => void;
  resetFilter: () => void;
  /** Start the list over with only these filters, for a link to it from another page (which loads it on arrival). */
  showOnly: (filter: Partial<TransactionFilter>) => void;
  setSelectedTransaction: (transaction: Transaction | null) => void;
  fetchSummary: (startDate: string, endDate: string, groupBy?: string) => Promise<void>;
  clearError: () => void;
  addCategoryFilter: (categoryId: number) => void;
  removeCategoryFilter: (categoryId: number) => void;
  clearCategoryFilter: () => void;
}

/** Number of the newest list request: when filters change quickly, an older answer may arrive last and is ignored. */
let latestFetch = 0;

const defaultFilter: TransactionFilter = {
  startDate: "",
  endDate: "",
  categoryId: undefined,
  categoryIds: [],
  type: undefined,
  searchTerm: "",
  sortBy: "TransactionDate",
  sortDescending: true,
  pageNumber: 1,
  pageSize: 20,
};

export const useTransactionStore = create<TransactionStore>((set, get) => ({
  transactions: [],
  selectedTransaction: null,
  isLoading: false,
  error: null,
  filter: { ...defaultFilter },
  pagination: {
    totalCount: 0,
    pageNumber: 1,
    pageSize: 20,
    totalPages: 0,
  },
  summary: null,
  loadedPages: 1,
  isLoadingMore: false,

  fetchTransactions: async () => {
    const request = ++latestFetch;
    set({ isLoading: true, error: null });
    try {
      // Reload everything currently shown in one request, so a refresh (after an edit, delete or
      // undo) doesn't drop the pages the user loaded with "Load more".
      const { filter, loadedPages } = get();
      const basePageSize = filter.pageSize || 20;
      const response = await TransactionService.getTransactions({
        ...filter,
        pageNumber: 1,
        pageSize: basePageSize * loadedPages,
      });
      if (request !== latestFetch) return;
      // Handle backend response pagination data (camelCase)
      const totalCount = response.pagination?.totalCount || 0;

      set({
        transactions: response.items,
        pagination: {
          totalCount,
          pageNumber: loadedPages,
          pageSize: basePageSize,
          totalPages: Math.ceil(totalCount / basePageSize),
        },
        isLoading: false,
      });
    } catch (error: unknown) {
      if (request !== latestFetch) return;
      set({
        isLoading: false,
        error: getErrorMessage(error, "Failed to load transactions"),
      });
    }
  },

  loadMoreTransactions: async () => {
    const { filter, loadedPages, transactions, pagination, isLoadingMore } = get();
    if (isLoadingMore || transactions.length >= pagination.totalCount) return;
    set({ isLoadingMore: true, error: null });
    try {
      const basePageSize = filter.pageSize || 20;
      const response = await TransactionService.getTransactions({
        ...filter,
        pageNumber: loadedPages + 1,
        pageSize: basePageSize,
      });
      // The filter changed meanwhile: these rows belong to the old list
      if (get().filter !== filter) {
        set({ isLoadingMore: false });
        return;
      }
      set((state) => {
        // A row can shift pages if something was added meanwhile; don't show it twice.
        const seen = new Set(state.transactions.map((t) => t.id));
        return {
          transactions: [...state.transactions, ...response.items.filter((t) => !seen.has(t.id))],
          loadedPages: loadedPages + 1,
          pagination: {
            ...state.pagination,
            totalCount: response.pagination?.totalCount ?? state.pagination.totalCount,
            pageNumber: loadedPages + 1,
          },
          isLoadingMore: false,
        };
      });
    } catch (error: unknown) {
      set({ isLoadingMore: false, error: getErrorMessage(error, "Failed to load transactions") });
    }
  },

  fetchTransaction: async (id: number) => {
    set({ isLoading: true, error: null });
    try {
      const transaction = await TransactionService.getTransactionById(id);
      set({ selectedTransaction: transaction, isLoading: false });
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: getErrorMessage(error, `Failed to load transaction ${id}`),
      });
    }
  },

  createTransaction: async (data: CreateTransactionRequest) => {
    set({ isLoading: true, error: null });
    try {
      const transaction = await TransactionService.createTransaction(data);
      
      // Refresh transactions to ensure the new one appears
      await get().fetchTransactions();
      set({ isLoading: false });
      return transaction;
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: getErrorMessage(error, "Failed to create transaction"),
      });
      throw error;
    }
  },

  createTransactionBatch: async (data: CreateTransactionRequest[]) => {
    set({ isLoading: true, error: null });
    try {
      const transactions = await TransactionService.createTransactionBatch(data);
      await get().fetchTransactions();
      set({ isLoading: false });
      return transactions;
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: getErrorMessage(error, "Failed to create transactions"),
      });
      throw error;
    }
  },

  updateTransaction: async (id: number, data: UpdateTransactionRequest) => {
    set({ isLoading: true, error: null });
    try {
      const transaction = await TransactionService.updateTransaction(id, data);
      await get().fetchTransactions();
      set({ isLoading: false });
      return transaction;
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: getErrorMessage(error, "Failed to update transaction"),
      });
      throw error;
    }
  },

  deleteTransaction: async (id: number) => {
    set({ isLoading: true, error: null });
    try {
      await TransactionService.deleteTransaction(id);
      await get().fetchTransactions();
      set({ isLoading: false });
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: getErrorMessage(error, "Failed to delete transaction"),
      });
      throw error;
    }
  },

  setFilter: (newFilter: Partial<TransactionFilter>) => {
    // Reset page to 1 if changing something other than page
    const resetPage = Object.keys(newFilter).some(
      (key) => key !== "pageNumber"
    );

    set((state) => ({
      filter: {
        ...state.filter,
        ...newFilter,
        ...(resetPage ? { pageNumber: 1 } : {}),
      },
      // A new filter starts from the first page again
      ...(resetPage ? { loadedPages: 1 } : {}),
    }));

    // Automatically fetch with new filter
    void get().fetchTransactions();
  },

  resetFilter: () => {
    set({ filter: { ...defaultFilter }, loadedPages: 1 });
    void get().fetchTransactions();
  },

  showOnly: (filter: Partial<TransactionFilter>) => {
    set({ filter: { ...defaultFilter, ...filter }, loadedPages: 1 });
  },

  hideTransaction: (id: number) => {
    set((state) => ({
      transactions: state.transactions.filter((t) => t.id !== id),
      pagination: { ...state.pagination, totalCount: Math.max(0, state.pagination.totalCount - 1) },
    }));
  },

  setSelectedTransaction: (transaction: Transaction | null) => {
    set({ selectedTransaction: transaction });
  },

  fetchSummary: async (
    startDate: string,
    endDate: string,
    groupBy: string = "category"
  ) => {
    set({ isLoading: true, error: null });
    try {
      const summary = await TransactionService.getTransactionSummary(
        startDate,
        endDate,
        groupBy
      );
      set({ summary, isLoading: false });
    } catch (error: unknown) {
      set({
        isLoading: false,
        error: getErrorMessage(error, "Failed to load summary"),
      });
    }
  },

  clearError: () => set({ error: null }),
  
  // New methods for handling multiple category filters
  addCategoryFilter: (categoryId: number) => {
    set((state) => {
      // Create a new array with existing category IDs (or empty array if none)
      const currentCategoryIds = state.filter.categoryIds || [];
      
      // Only add if it doesn't already exist in the array
      if (!currentCategoryIds.includes(categoryId)) {
        const newCategoryIds = [...currentCategoryIds, categoryId];
        
        return {
          filter: {
            ...state.filter,
            categoryIds: newCategoryIds,
            // Remove single categoryId for clarity
            categoryId: undefined,
            pageNumber: 1, // Reset to first page when changing filters
          },
        };
      }
      return state;
    });
    
    // Fetch transactions with the updated filter
    void get().fetchTransactions();
  },
  
  removeCategoryFilter: (categoryId: number) => {
    set((state) => {
      const currentCategoryIds = state.filter.categoryIds || [];
      
      // Remove the specified category ID
      const newCategoryIds = currentCategoryIds.filter(id => id !== categoryId);
      
      return {
        filter: {
          ...state.filter,
          categoryIds: newCategoryIds,
          pageNumber: 1, // Reset to first page when changing filters
        },
      };
    });
    
    // Fetch transactions with the updated filter
    void get().fetchTransactions();
  },
  
  clearCategoryFilter: () => {
    set((state) => ({
      filter: {
        ...state.filter,
        categoryIds: [],
        categoryId: undefined,
        pageNumber: 1, // Reset to first page when changing filters
      },
    }));
    
    // Fetch transactions with the updated filter
    void get().fetchTransactions();
  },
}));
