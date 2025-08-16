import { 
  Account, 
  AccountType, 
  AccountWithStats, 
  CreateAccountRequest, 
  UpdateAccountRequest, 
  UpdateBalanceRequest
} from '../../types';
import apiClient from './apiClient';

const accountService = {
  /**
   * Get all accounts for the current user
   */
  getAccounts: async (): Promise<Account[]> => {
    const response = await apiClient.get<Account[]>('/accounts');
    return response.data || [];
  },

  /**
   * Get account by ID
   */
  getAccount: async (id: number): Promise<Account | null> => {
    try {
      const response = await apiClient.get<Account>(`/accounts/${id}`);
      return response.data || null;
    } catch (error) {
      console.error('Error fetching account:', error);
      return null;
    }
  },

  /**
   * Get account with transaction statistics
   */
  getAccountWithStats: async (id: number): Promise<AccountWithStats | null> => {
    try {
      const response = await apiClient.get<AccountWithStats>(`/accounts/${id}/stats`);
      return response.data || null;
    } catch (error) {
      console.error('Error fetching account stats:', error);
      return null;
    }
  },

  /**
   * Get accounts by type
   */
  getAccountsByType: async (type: AccountType): Promise<Account[]> => {
    const response = await apiClient.get<Account[]>(`/accounts/type/${type}`);
    return response.data || [];
  },

  /**
   * Get the default account for the current user
   */
  getDefaultAccount: async (): Promise<Account | null> => {
    try {
      const response = await apiClient.get<Account>(`/accounts/default`);
      return response.data || null;
    } catch (error) {
      console.error('Error fetching default account:', error);
      return null;
    }
  },

  /**
   * Create a new account
   */
  createAccount: async (account: CreateAccountRequest): Promise<Account> => {
    const response = await apiClient.post<Account>('/accounts', account);
    return response.data;
  },

  /**
   * Update an existing account
   */
  updateAccount: async (id: number, account: UpdateAccountRequest): Promise<Account> => {
    const response = await apiClient.put<Account>(`/accounts/${id}`, account);
    return response.data;
  },

  /**
   * Set an account as the default account
   */
  setDefaultAccount: async (id: number): Promise<void> => {
    await apiClient.put(`/accounts/${id}/set-default`);
  },

  /**
   * Update account balance
   */
  updateBalance: async (id: number, request: UpdateBalanceRequest): Promise<void> => {
    await apiClient.put(`/accounts/${id}/balance`, request);
  },

  /**
   * Deactivate an account (soft delete)
   */
  deactivateAccount: async (id: number): Promise<void> => {
    await apiClient.delete(`/accounts/${id}`);
  },

  /**
   * Delete an account permanently and transfer all transactions to another account
   */
  deleteAccountWithTransfer: async (accountId: number, transferToAccountId: number): Promise<void> => {
    await apiClient.delete(`/accounts/${accountId}/delete-with-transfer?transferToAccountId=${transferToAccountId}`);
  },

  /**
   * Get account type display name
   */
  getAccountTypeDisplayName: (type: AccountType): string => {
    switch (type) {
      case AccountType.Checking:
        return 'Checking';
      case AccountType.Savings:
        return 'Savings';
      case AccountType.CreditCard:
        return 'Credit Card';
      case AccountType.Cash:
        return 'Cash';
      case AccountType.Investment:
        return 'Investment';
      case AccountType.Loan:
        return 'Loan';
      case AccountType.Other:
        return 'Other';
      default:
        return 'Unknown';
    }
  },

  /**
   * Get account type icon
   */
  getAccountTypeIcon: (type: AccountType): string => {
    switch (type) {
      case AccountType.Checking:
        return 'building-columns';
      case AccountType.Savings:
        return 'piggy-bank';
      case AccountType.CreditCard:
        return 'credit-card';
      case AccountType.Cash:
        return 'banknotes';
      case AccountType.Investment:
        return 'chart-line';
      case AccountType.Loan:
        return 'hand-coins';
      case AccountType.Other:
        return 'wallet';
      default:
        return 'wallet';
    }
  },

  /**
   * Get account type options for dropdowns
   */
  getAccountTypeOptions: () => {
    return Object.values(AccountType)
      .filter(value => typeof value === 'number')
      .map(type => ({
        value: type as AccountType,
        label: accountService.getAccountTypeDisplayName(type as AccountType),
        icon: accountService.getAccountTypeIcon(type as AccountType)
      }));
  }
};

export default accountService;