// src/services/api/recurringTransactionService.ts
import apiClient from './apiClient';
import {
  RecurringTransaction,
  CreateRecurringTransactionRequest,
  UpdateRecurringTransactionRequest,
  RecurringTransactionExecution,
  ApproveExecutionRequest,
  RejectExecutionRequest,
  PagedResponse,
} from '../../types';

const BASE = '/recurring-transactions';

/** The backend caps page size at 100; a user rarely has more rules than that. */
const LIST_PAGE_SIZE = 100;

const recurringTransactionService = {
  async getRecurringTransactions(): Promise<PagedResponse<RecurringTransaction>> {
    const response = await apiClient.get<PagedResponse<RecurringTransaction>>(BASE, {
      params: { pageNumber: 1, pageSize: LIST_PAGE_SIZE },
    });
    return response.data;
  },

  async createRecurringTransaction(data: CreateRecurringTransactionRequest): Promise<RecurringTransaction> {
    const response = await apiClient.post<RecurringTransaction>(BASE, data);
    return response.data;
  },

  async updateRecurringTransaction(id: number, data: UpdateRecurringTransactionRequest): Promise<RecurringTransaction> {
    const response = await apiClient.put<RecurringTransaction>(`${BASE}/${id}`, data);
    return response.data;
  },

  async deleteRecurringTransaction(id: number): Promise<void> {
    await apiClient.delete(`${BASE}/${id}`);
  },

  async pauseRecurringTransaction(id: number): Promise<RecurringTransaction> {
    const response = await apiClient.post<RecurringTransaction>(`${BASE}/${id}/pause`);
    return response.data;
  },

  async resumeRecurringTransaction(id: number): Promise<RecurringTransaction> {
    const response = await apiClient.post<RecurringTransaction>(`${BASE}/${id}/resume`);
    return response.data;
  },

  async getPendingApprovals(): Promise<PagedResponse<RecurringTransactionExecution>> {
    const response = await apiClient.get<PagedResponse<RecurringTransactionExecution>>(`${BASE}/pending-approval`, {
      params: { pageNumber: 1, pageSize: LIST_PAGE_SIZE },
    });
    return response.data;
  },

  async approveExecution(executionId: number, data: ApproveExecutionRequest = {}): Promise<RecurringTransactionExecution> {
    const response = await apiClient.post<RecurringTransactionExecution>(`${BASE}/executions/${executionId}/approve`, data);
    return response.data;
  },

  async rejectExecution(executionId: number, data: RejectExecutionRequest): Promise<RecurringTransactionExecution> {
    const response = await apiClient.post<RecurringTransactionExecution>(`${BASE}/executions/${executionId}/reject`, data);
    return response.data;
  },
};

export default recurringTransactionService;
