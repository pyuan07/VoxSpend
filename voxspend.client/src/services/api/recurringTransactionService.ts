// src/services/api/recurringTransactionService.ts
import apiClient from './apiClient';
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
  PagedResponse,
} from '../../types';

class RecurringTransactionService {
  /**
   * Get paginated recurring transactions with filtering
   */
  async getRecurringTransactions(
    filters: RecurringTransactionFilter = {}
  ): Promise<PagedResponse<RecurringTransaction>> {
    const queryParams = new URLSearchParams();
    
    if (filters.pageNumber) queryParams.append('pageNumber', filters.pageNumber.toString());
    if (filters.pageSize) queryParams.append('pageSize', filters.pageSize.toString());
    if (filters.status !== undefined) queryParams.append('status', filters.status.toString());
    if (filters.type !== undefined) queryParams.append('type', filters.type.toString());
    if (filters.pattern !== undefined) queryParams.append('pattern', filters.pattern.toString());
    if (filters.categoryId) queryParams.append('categoryId', filters.categoryId.toString());
    if (filters.accountId) queryParams.append('accountId', filters.accountId.toString());
    if (filters.searchTerm) queryParams.append('searchTerm', filters.searchTerm);
    if (filters.startDate) queryParams.append('startDate', filters.startDate);
    if (filters.endDate) queryParams.append('endDate', filters.endDate);

    const response = await apiClient.get<PagedResponse<RecurringTransaction>>(
      `/recurring-transactions?${queryParams.toString()}`
    );
    
    return response.data;
  }

  /**
   * Get a specific recurring transaction by ID
   */
  async getRecurringTransaction(id: number): Promise<RecurringTransaction> {
    const response = await apiClient.get<RecurringTransaction>(
      `/recurring-transactions/${id}`
    );
    return response.data;
  }

  /**
   * Create a new recurring transaction
   */
  async createRecurringTransaction(
    data: CreateRecurringTransactionRequest
  ): Promise<RecurringTransaction> {
    const response = await apiClient.post<RecurringTransaction>(
      '/recurring-transactions',
      data
    );
    return response.data;
  }

  /**
   * Update an existing recurring transaction
   */
  async updateRecurringTransaction(
    id: number,
    data: UpdateRecurringTransactionRequest
  ): Promise<RecurringTransaction> {
    const response = await apiClient.put<RecurringTransaction>(
      `/recurring-transactions/${id}`,
      data
    );
    return response.data;
  }

  /**
   * Delete a recurring transaction
   */
  async deleteRecurringTransaction(id: number): Promise<void> {
    await apiClient.delete(`/recurring-transactions/${id}`);
  }

  /**
   * Get recurring transactions that need approval
   */
  async getPendingApprovals(
    pageNumber: number = 1,
    pageSize: number = 20
  ): Promise<PagedResponse<RecurringTransactionExecution>> {
    const response = await apiClient.get<PagedResponse<RecurringTransactionExecution>>(
      `/recurring-transactions/pending-approval?pageNumber=${pageNumber}&pageSize=${pageSize}`
    );
    return response.data;
  }

  /**
   * Get execution history for a recurring transaction
   */
  async getExecutionHistory(
    recurringTransactionId: number,
    pageNumber: number = 1,
    pageSize: number = 20
  ): Promise<PagedResponse<RecurringTransactionExecution>> {
    const response = await apiClient.get<PagedResponse<RecurringTransactionExecution>>(
      `/recurring-transactions/${recurringTransactionId}/executions?pageNumber=${pageNumber}&pageSize=${pageSize}`
    );
    return response.data;
  }

  /**
   * Approve a pending execution
   */
  async approveExecution(
    executionId: number,
    approvalData: ApproveExecutionRequest
  ): Promise<RecurringTransactionExecution> {
    const response = await apiClient.post<RecurringTransactionExecution>(
      `/recurring-transactions/executions/${executionId}/approve`,
      approvalData
    );
    return response.data;
  }

  /**
   * Reject a pending execution
   */
  async rejectExecution(
    executionId: number,
    rejectionData: RejectExecutionRequest
  ): Promise<RecurringTransactionExecution> {
    const response = await apiClient.post<RecurringTransactionExecution>(
      `/recurring-transactions/executions/${executionId}/reject`,
      rejectionData
    );
    return response.data;
  }

  /**
   * Pause a recurring transaction
   */
  async pauseRecurringTransaction(id: number): Promise<RecurringTransaction> {
    const response = await apiClient.post<RecurringTransaction>(
      `/recurring-transactions/${id}/pause`
    );
    return response.data;
  }

  /**
   * Resume a paused recurring transaction
   */
  async resumeRecurringTransaction(id: number): Promise<RecurringTransaction> {
    const response = await apiClient.post<RecurringTransaction>(
      `/recurring-transactions/${id}/resume`
    );
    return response.data;
  }

  /**
   * Perform bulk actions on executions
   */
  async performBulkAction(
    bulkActionData: BulkExecutionActionRequest
  ): Promise<RecurringTransactionExecution[]> {
    const response = await apiClient.post<RecurringTransactionExecution[]>(
      `/recurring-transactions/executions/bulk-action`,
      bulkActionData
    );
    return response.data;
  }

  /**
   * Get execution summary for a recurring transaction
   */
  async getExecutionSummary(recurringTransactionId: number): Promise<ExecutionSummary> {
    const response = await apiClient.get<ExecutionSummary>(
      `/recurring-transactions/${recurringTransactionId}/execution-summary`
    );
    return response.data;
  }


  /**
   * Get upcoming executions for the next N days
   */
  async getUpcomingExecutions(
    daysAhead: number = 30
  ): Promise<RecurringTransactionExecution[]> {
    const response = await apiClient.get<RecurringTransactionExecution[]>(
      `/recurring-transactions/upcoming?daysAhead=${daysAhead}`
    );
    return response.data;
  }

  /**
   * Get recurring transactions by category
   */
  async getRecurringTransactionsByCategory(
    categoryId: number
  ): Promise<RecurringTransaction[]> {
    const response = await apiClient.get<RecurringTransaction[]>(
      `/recurring-transactions/by-category/${categoryId}`
    );
    return response.data;
  }

  /**
   * Get recurring transactions by account
   */
  async getRecurringTransactionsByAccount(
    accountId: number
  ): Promise<RecurringTransaction[]> {
    const response = await apiClient.get<RecurringTransaction[]>(
      `/recurring-transactions/by-account/${accountId}`
    );
    return response.data;
  }
}

export default new RecurringTransactionService();