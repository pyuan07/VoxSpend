import { 
  Account, 
  AccountType, 
  CreateAccountRequest, 
  UpdateAccountRequest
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
   * Delete an account permanently and transfer all transactions to another account
   */
  deleteAccountWithTransfer: async (accountId: number, transferToAccountId: number): Promise<void> => {
    await apiClient.delete(`/accounts/${accountId}/delete-with-transfer?transferToAccountId=${transferToAccountId}`);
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
   * Account types for dropdowns; label them with `accountTypes.*` (lib/money.ts `accountTypeKey`)
   */
  getAccountTypeOptions: () => {
    return Object.values(AccountType)
      .filter(value => typeof value === 'number')
      .map(type => ({
        value: type as AccountType,
        icon: accountService.getAccountTypeIcon(type as AccountType)
      }));
  }
};

export default accountService;