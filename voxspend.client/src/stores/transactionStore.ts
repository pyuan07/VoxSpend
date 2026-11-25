// src/stores/transactionStore.ts
import { create } from "zustand";
import TransactionService from "../services/api/transactionService";
import {
  Transaction,
  TransactionFilter,
  CreateTransactionRequest,
  UpdateTransactionRequest,
  TransactionSummary,
} from "../types";
import { asApiError } from "@/lib/utils";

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

  fetchTransactions: () => Promise<void>;
  fetchTransaction: (id: number) => Promise<void>;
  createTransaction: (data: CreateTransactionRequest) => Promise<Transaction>;
  createTransactionBatch: (data: CreateTransactionRequest[]) => Promise<Transaction[]>;
  updateTransaction: (id: number, data: UpdateTransactionRequest) => Promise<Transaction>;
  deleteTransaction: (id: number) => Promise<void>;
  setFilter: (filter: Partial<TransactionFilter>) => void;
  resetFilter: () => void;
  setSelectedTransaction: (transaction: Transaction | null) => void;
  fetchSummary: (startDate: string, endDate: string, groupBy?: string) => Promise<void>;
  clearError: () => void;
  addCategoryFilter: (categoryId: number) => void;
  removeCategoryFilter: (categoryId: number) => void;
  clearCategoryFilter: () => void;
}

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

  fetchTransactions: async () => {
    set({ isLoading: true, error: null });
    try {
      const response = await TransactionService.getTransactions(get().filter);
      // Handle backend response pagination data (camelCase)
      const paginationData = response.pagination;
      const totalCount = paginationData.totalCount || 0;
      const pageSize = paginationData.pageSize || 20;
      // Use pageNumber from filter state as backend may not provide it
      const backendTotalPages = paginationData.totalPages || 0;
      
      // Calculate total pages to ensure correct pagination
      const calculatedTotalPages = Math.ceil(totalCount / pageSize);
      
      set((state) => ({
        transactions: response.items,
        pagination: {
          totalCount: totalCount,
          pageNumber: state.filter.pageNumber || 1, // Use filter's pageNumber instead of backend response
          pageSize: pageSize,
          totalPages: Math.max(backendTotalPages, calculatedTotalPages),
        },
        isLoading: false,
      }));
    } catch (caught) {
      const error = asApiError(caught);
      set({
        isLoading: false,
        error: error.message || "Failed to load transactions",
      });
    }
  },

  fetchTransaction: async (id: number) => {
    set({ isLoading: true, error: null });
    try {
      const transaction = await TransactionService.getTransactionById(id);
      set({ selectedTransaction: transaction, isLoading: false });
    } catch (caught) {
      const error = asApiError(caught);
      set({
        isLoading: false,
        error: error.message || `Failed to load transaction ${id}`,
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
    } catch (caught) {
      const error = asApiError(caught);
      set({
        isLoading: false,
        error: error.message || "Failed to create transaction",
      });
      throw error;
    }
  },

  createTransactionBatch: async (data: CreateTransactionRequest[]) => {
    set({ isLoading: true, error: null });
    try {
      const transactions = await TransactionService.createTransactionBatch(data);
      get().fetchTransactions(); // Refresh transactions
      set({ isLoading: false });
      return transactions;
    } catch (caught) {
      const error = asApiError(caught);
      set({
        isLoading: false,
        error: error.message || "Failed to create transactions",
      });
      throw error;
    }
  },

  updateTransaction: async (id: number, data: UpdateTransactionRequest) => {
    set({ isLoading: true, error: null });
    try {
      const transaction = await TransactionService.updateTransaction(id, data);
      get().fetchTransactions(); // Refresh transactions
      set({ isLoading: false });
      return transaction;
    } catch (caught) {
      const error = asApiError(caught);
      set({
        isLoading: false,
        error: error.message || "Failed to update transaction",
      });
      throw error;
    }
  },

  deleteTransaction: async (id: number) => {
    set({ isLoading: true, error: null });
    try {
      await TransactionService.deleteTransaction(id);
      get().fetchTransactions(); // Refresh transactions
      set({ isLoading: false });
    } catch (caught) {
      const error = asApiError(caught);
      set({
        isLoading: false,
        error: error.message || "Failed to delete transaction",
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
    }));

    // Automatically fetch with new filter
    get().fetchTransactions();
  },

  resetFilter: () => {
    set({ filter: { ...defaultFilter } });
    get().fetchTransactions();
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
    } catch (caught) {
      const error = asApiError(caught);
      set({
        isLoading: false,
        error: error.message || "Failed to load summary",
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
    get().fetchTransactions();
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
    get().fetchTransactions();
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
    get().fetchTransactions();
  },
}));
