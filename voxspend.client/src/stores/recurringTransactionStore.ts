// src/stores/recurringTransactionStore.ts
import { create } from "zustand";
import recurringTransactionService from "../services/api/recurringTransactionService";
import {
  RecurringTransaction,
  CreateRecurringTransactionRequest,
  UpdateRecurringTransactionRequest,
  RecurringTransactionFilter,
  RecurringTransactionExecution,
  ApproveExecutionRequest,
  RejectExecutionRequest,
  BulkExecutionActionRequest,
  ExecutionSummary,
  RecurringTransactionStatus,
} from "../types";

interface RecurringTransactionStore {
  // State
  recurringTransactions: RecurringTransaction[];
  selectedRecurringTransaction: RecurringTransaction | null;
  executions: RecurringTransactionExecution[];
  pendingApprovals: RecurringTransactionExecution[];
  isLoading: boolean;
  error: string | null;
  filter: RecurringTransactionFilter;
  pagination: {
    totalCount: number;
    pageNumber: number;
    pageSize: number;
    totalPages: number;
  };
  executionsPagination: {
    totalCount: number;
    pageNumber: number;
    pageSize: number;
    totalPages: number;
  };

  // Actions
  fetchRecurringTransactions: () => Promise<void>;
  fetchRecurringTransaction: (id: number) => Promise<void>;
  createRecurringTransaction: (data: CreateRecurringTransactionRequest) => Promise<RecurringTransaction>;
  updateRecurringTransaction: (id: number, data: UpdateRecurringTransactionRequest) => Promise<RecurringTransaction>;
  deleteRecurringTransaction: (id: number) => Promise<void>;
  pauseRecurringTransaction: (id: number) => Promise<void>;
  resumeRecurringTransaction: (id: number) => Promise<void>;
  
  // Execution management
  fetchPendingApprovals: () => Promise<void>;
  fetchExecutionHistory: (recurringTransactionId: number) => Promise<void>;
  approveExecution: (executionId: number, approvalData: ApproveExecutionRequest) => Promise<void>;
  rejectExecution: (executionId: number, rejectionData: RejectExecutionRequest) => Promise<void>;
  performBulkAction: (bulkActionData: BulkExecutionActionRequest) => Promise<void>;
  
  // Dashboard and summary
  fetchDashboardSummary: () => Promise<void>;
  fetchExecutionSummary: (recurringTransactionId: number) => Promise<ExecutionSummary>;
  
  // Filter and state management
  setFilter: (filter: Partial<RecurringTransactionFilter>) => void;
  resetFilter: () => void;
  setSelectedRecurringTransaction: (transaction: RecurringTransaction | null) => void;
  clearError: () => void;
}

const defaultFilter: RecurringTransactionFilter = {
  status: undefined,
  type: undefined,
  categoryId: undefined,
  accountId: undefined,
  pattern: undefined,
  startDate: "",
  endDate: "",
  searchTerm: "",
  pageNumber: 1,
  pageSize: 20,
};

export const useRecurringTransactionStore = create<RecurringTransactionStore>((set, get) => ({
  // Initial state
  recurringTransactions: [],
  selectedRecurringTransaction: null,
  executions: [],
  pendingApprovals: [],
  isLoading: false,
  error: null,
  filter: defaultFilter,
  pagination: {
    totalCount: 0,
    pageNumber: 1,
    pageSize: 20,
    totalPages: 0,
  },
  executionsPagination: {
    totalCount: 0,
    pageNumber: 1,
    pageSize: 20,
    totalPages: 0,
  },

  // Fetch recurring transactions with current filter
  fetchRecurringTransactions: async () => {
    set({ isLoading: true, error: null });
    try {
      const { filter } = get();
      const result = await recurringTransactionService.getRecurringTransactions(filter);
      
      set({
        recurringTransactions: result.items,
        pagination: {
          totalCount: result.pagination.totalCount,
          pageNumber: result.pagination.page,
          pageSize: result.pagination.pageSize,
          totalPages: result.pagination.totalPages,
        },
        isLoading: false,
      });
    } catch (error: any) {
      console.error('Failed to fetch recurring transactions:', error);
      set({
        error: error.response?.data?.message || "Failed to fetch recurring transactions",
        isLoading: false,
      });
    }
  },

  // Fetch specific recurring transaction
  fetchRecurringTransaction: async (id: number) => {
    set({ isLoading: true, error: null });
    try {
      const transaction = await recurringTransactionService.getRecurringTransaction(id);
      set({
        selectedRecurringTransaction: transaction,
        isLoading: false,
      });
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to fetch recurring transaction",
        isLoading: false,
      });
    }
  },

  // Create recurring transaction
  createRecurringTransaction: async (data: CreateRecurringTransactionRequest) => {
    set({ isLoading: true, error: null });
    try {
      const newTransaction = await recurringTransactionService.createRecurringTransaction(data);
      
      // Add to current list
      set((state) => ({
        recurringTransactions: [newTransaction, ...state.recurringTransactions],
        isLoading: false,
      }));
      
      return newTransaction;
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to create recurring transaction",
        isLoading: false,
      });
      throw error;
    }
  },

  // Update recurring transaction
  updateRecurringTransaction: async (id: number, data: UpdateRecurringTransactionRequest) => {
    set({ isLoading: true, error: null });
    try {
      const updatedTransaction = await recurringTransactionService.updateRecurringTransaction(id, data);
      
      // Update in current list
      set((state) => ({
        recurringTransactions: state.recurringTransactions.map((t) =>
          t.id === id ? updatedTransaction : t
        ),
        selectedRecurringTransaction: state.selectedRecurringTransaction?.id === id 
          ? updatedTransaction 
          : state.selectedRecurringTransaction,
        isLoading: false,
      }));
      
      return updatedTransaction;
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to update recurring transaction",
        isLoading: false,
      });
      throw error;
    }
  },

  // Delete recurring transaction
  deleteRecurringTransaction: async (id: number) => {
    set({ isLoading: true, error: null });
    try {
      await recurringTransactionService.deleteRecurringTransaction(id);
      
      // Remove from current list
      set((state) => ({
        recurringTransactions: state.recurringTransactions.filter((t) => t.id !== id),
        selectedRecurringTransaction: state.selectedRecurringTransaction?.id === id 
          ? null 
          : state.selectedRecurringTransaction,
        isLoading: false,
      }));
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to delete recurring transaction",
        isLoading: false,
      });
      throw error;
    }
  },

  // Pause recurring transaction
  pauseRecurringTransaction: async (id: number) => {
    set({ isLoading: true, error: null });
    try {
      const updatedTransaction = await recurringTransactionService.pauseRecurringTransaction(id);
      
      // Update status in current list
      set((state) => ({
        recurringTransactions: state.recurringTransactions.map((t) =>
          t.id === id ? { ...t, status: RecurringTransactionStatus.Paused } : t
        ),
        selectedRecurringTransaction: state.selectedRecurringTransaction?.id === id 
          ? updatedTransaction 
          : state.selectedRecurringTransaction,
        isLoading: false,
      }));
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to pause recurring transaction",
        isLoading: false,
      });
      throw error;
    }
  },

  // Resume recurring transaction
  resumeRecurringTransaction: async (id: number) => {
    set({ isLoading: true, error: null });
    try {
      const updatedTransaction = await recurringTransactionService.resumeRecurringTransaction(id);
      
      // Update status in current list
      set((state) => ({
        recurringTransactions: state.recurringTransactions.map((t) =>
          t.id === id ? { ...t, status: RecurringTransactionStatus.Active } : t
        ),
        selectedRecurringTransaction: state.selectedRecurringTransaction?.id === id 
          ? updatedTransaction 
          : state.selectedRecurringTransaction,
        isLoading: false,
      }));
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to resume recurring transaction",
        isLoading: false,
      });
      throw error;
    }
  },

  // Fetch pending approvals
  fetchPendingApprovals: async () => {
    set({ isLoading: true, error: null });
    try {
      const result = await recurringTransactionService.getPendingApprovals();
      set({
        pendingApprovals: result.items,
        isLoading: false,
      });
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to fetch pending approvals",
        isLoading: false,
      });
    }
  },

  // Fetch execution history
  fetchExecutionHistory: async (recurringTransactionId: number) => {
    set({ isLoading: true, error: null });
    try {
      const result = await recurringTransactionService.getExecutionHistory(recurringTransactionId);
      set({
        executions: result.items,
        executionsPagination: {
          totalCount: result.pagination.totalCount,
          pageNumber: result.pagination.page,
          pageSize: result.pagination.pageSize,
          totalPages: result.pagination.totalPages,
        },
        isLoading: false,
      });
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to fetch execution history",
        isLoading: false,
      });
    }
  },

  // Approve execution
  approveExecution: async (executionId: number, approvalData: ApproveExecutionRequest) => {
    set({ isLoading: true, error: null });
    try {
      const updatedExecution = await recurringTransactionService.approveExecution(executionId, approvalData);
      
      // Update in pending approvals and executions lists
      set((state) => ({
        pendingApprovals: state.pendingApprovals.filter((e) => e.id !== executionId),
        executions: state.executions.map((e) => e.id === executionId ? updatedExecution : e),
        isLoading: false,
      }));
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to approve execution",
        isLoading: false,
      });
      throw error;
    }
  },

  // Reject execution
  rejectExecution: async (executionId: number, rejectionData: RejectExecutionRequest) => {
    set({ isLoading: true, error: null });
    try {
      const updatedExecution = await recurringTransactionService.rejectExecution(executionId, rejectionData);
      
      // Update in pending approvals and executions lists
      set((state) => ({
        pendingApprovals: state.pendingApprovals.filter((e) => e.id !== executionId),
        executions: state.executions.map((e) => e.id === executionId ? updatedExecution : e),
        isLoading: false,
      }));
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to reject execution",
        isLoading: false,
      });
      throw error;
    }
  },

  // Perform bulk action
  performBulkAction: async (bulkActionData: BulkExecutionActionRequest) => {
    set({ isLoading: true, error: null });
    try {
      const updatedExecutions = await recurringTransactionService.performBulkAction(bulkActionData);
      
      // Update executions in state
      set((state) => ({
        pendingApprovals: state.pendingApprovals.filter(
          (e) => !bulkActionData.executionIds.includes(e.id)
        ),
        executions: state.executions.map((e) => {
          const updated = updatedExecutions.find((u) => u.id === e.id);
          return updated || e;
        }),
        isLoading: false,
      }));
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to perform bulk action",
        isLoading: false,
      });
      throw error;
    }
  },


  // Fetch execution summary
  fetchExecutionSummary: async (recurringTransactionId: number) => {
    try {
      return await recurringTransactionService.getExecutionSummary(recurringTransactionId);
    } catch (error: any) {
      set({
        error: error.response?.data?.message || "Failed to fetch execution summary",
      });
      throw error;
    }
  },

  // Set filter
  setFilter: (newFilter: Partial<RecurringTransactionFilter>) => {
    set((state) => ({
      filter: { ...state.filter, ...newFilter, pageNumber: 1 }, // Reset to first page when filtering
    }));
  },

  // Reset filter
  resetFilter: () => {
    set({ filter: defaultFilter });
  },

  // Set selected recurring transaction
  setSelectedRecurringTransaction: (transaction: RecurringTransaction | null) => {
    set({ selectedRecurringTransaction: transaction });
  },

  // Clear error
  clearError: () => {
    set({ error: null });
  },

  // Fetch dashboard summary (placeholder implementation)
  fetchDashboardSummary: async () => {
    // TODO: Implement dashboard summary fetching
    console.warn('fetchDashboardSummary not yet implemented');
  },
}));