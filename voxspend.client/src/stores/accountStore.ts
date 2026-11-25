import { create } from 'zustand';
import { devtools } from 'zustand/middleware';
import { Account, AccountType, AccountWithStats, CreateAccountRequest, UpdateAccountRequest } from '../types';
import accountService from '../services/api/accountService';
import { asApiError } from "@/lib/utils";

interface AccountState {
  // State
  accounts: Account[];
  selectedAccount: Account | null;
  defaultAccount: Account | null;
  isLoading: boolean;
  error: string | null;

  // Actions
  fetchAccounts: () => Promise<void>;
  fetchAccount: (id: number) => Promise<Account | null>;
  fetchAccountWithStats: (id: number) => Promise<AccountWithStats | null>;
  fetchAccountsByType: (type: AccountType) => Promise<Account[]>;
  fetchDefaultAccount: () => Promise<void>;
  createAccount: (account: CreateAccountRequest) => Promise<Account>;
  updateAccount: (id: number, account: UpdateAccountRequest) => Promise<Account>;
  setDefaultAccount: (id: number) => Promise<void>;
  updateBalance: (id: number, balance: number) => Promise<void>;
  deactivateAccount: (id: number) => Promise<void>;
  deleteAccountWithTransfer: (accountId: number, transferToAccountId: number) => Promise<void>;
  setSelectedAccount: (account: Account | null) => void;
  clearError: () => void;
  reset: () => void;
}

const initialState = {
  accounts: [],
  selectedAccount: null,
  defaultAccount: null,
  isLoading: false,
  error: null,
};

export const useAccountStore = create<AccountState>()(
  devtools(
    (set, get) => ({
      ...initialState,

      fetchAccounts: async () => {
        try {
          set({ isLoading: true, error: null });
          const accounts = await accountService.getAccounts();
          set({ accounts, isLoading: false });
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to fetch accounts',
            isLoading: false 
          });
        }
      },

      fetchAccount: async (id: number) => {
        try {
          set({ isLoading: true, error: null });
          const account = await accountService.getAccount(id);
          set({ isLoading: false });
          return account;
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to fetch account',
            isLoading: false 
          });
          return null;
        }
      },

      fetchAccountWithStats: async (id: number) => {
        try {
          set({ isLoading: true, error: null });
          const account = await accountService.getAccountWithStats(id);
          set({ isLoading: false });
          return account;
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to fetch account statistics',
            isLoading: false 
          });
          return null;
        }
      },

      fetchAccountsByType: async (type: AccountType) => {
        try {
          set({ isLoading: true, error: null });
          const accounts = await accountService.getAccountsByType(type);
          set({ isLoading: false });
          return accounts;
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to fetch accounts by type',
            isLoading: false 
          });
          return [];
        }
      },

      fetchDefaultAccount: async () => {
        try {
          set({ error: null });
          const defaultAccount = await accountService.getDefaultAccount();
          set({ defaultAccount });
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to fetch default account'
          });
        }
      },

      createAccount: async (accountData: CreateAccountRequest) => {
        try {
          set({ isLoading: true, error: null });
          const newAccount = await accountService.createAccount(accountData);
          
          // Add to accounts list
          const { accounts } = get();
          set({ accounts: [...accounts, newAccount], isLoading: false });
          
          // If this is the default account, update the default account state
          if (newAccount.isDefault) {
            set({ defaultAccount: newAccount });
          }
          
          return newAccount;
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to create account',
            isLoading: false 
          });
          throw error;
        }
      },

      updateAccount: async (id: number, accountData: UpdateAccountRequest) => {
        try {
          set({ isLoading: true, error: null });
          const updatedAccount = await accountService.updateAccount(id, accountData);
          
          // Update in accounts list
          const { accounts } = get();
          const updatedAccounts = accounts.map(account => 
            account.id === id ? updatedAccount : account
          );
          set({ accounts: updatedAccounts, isLoading: false });
          
          // Update selected account if it's the one being updated
          const { selectedAccount } = get();
          if (selectedAccount?.id === id) {
            set({ selectedAccount: updatedAccount });
          }
          
          // Update default account if it's the one being updated
          if (updatedAccount.isDefault) {
            set({ defaultAccount: updatedAccount });
          }
          
          return updatedAccount;
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to update account',
            isLoading: false 
          });
          throw error;
        }
      },

      setDefaultAccount: async (id: number) => {
        try {
          set({ isLoading: true, error: null });
          await accountService.setDefaultAccount(id);
          
          // Update accounts list - unset all defaults and set the new one
          const { accounts } = get();
          const updatedAccounts = accounts.map(account => ({
            ...account,
            isDefault: account.id === id
          }));
          
          const newDefaultAccount = updatedAccounts.find(account => account.id === id);
          
          set({ 
            accounts: updatedAccounts,
            defaultAccount: newDefaultAccount || null,
            isLoading: false 
          });
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to set default account',
            isLoading: false 
          });
          throw error;
        }
      },

      updateBalance: async (id: number, balance: number) => {
        try {
          set({ isLoading: true, error: null });
          await accountService.updateBalance(id, { balance });
          
          // Update in accounts list
          const { accounts } = get();
          const updatedAccounts = accounts.map(account => 
            account.id === id ? { ...account, balance } : account
          );
          set({ accounts: updatedAccounts, isLoading: false });
          
          // Update selected account if it's the one being updated
          const { selectedAccount } = get();
          if (selectedAccount?.id === id) {
            set({ selectedAccount: { ...selectedAccount, balance } });
          }
          
          // Update default account if it's the one being updated
          const { defaultAccount } = get();
          if (defaultAccount?.id === id) {
            set({ defaultAccount: { ...defaultAccount, balance } });
          }
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to update account balance',
            isLoading: false 
          });
          throw error;
        }
      },

      deactivateAccount: async (id: number) => {
        try {
          set({ isLoading: true, error: null });
          await accountService.deactivateAccount(id);
          
          // Remove from accounts list (or mark as inactive)
          const { accounts } = get();
          const updatedAccounts = accounts.filter(account => account.id !== id);
          set({ accounts: updatedAccounts, isLoading: false });
          
          // Clear selected account if it's the one being deactivated
          const { selectedAccount } = get();
          if (selectedAccount?.id === id) {
            set({ selectedAccount: null });
          }
          
          // Clear default account if it's the one being deactivated
          const { defaultAccount } = get();
          if (defaultAccount?.id === id) {
            set({ defaultAccount: null });
          }
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to deactivate account',
            isLoading: false 
          });
          throw error;
        }
      },

      deleteAccountWithTransfer: async (accountId: number, transferToAccountId: number) => {
        try {
          set({ isLoading: true, error: null });
          await accountService.deleteAccountWithTransfer(accountId, transferToAccountId);
          
          // Remove the deleted account from accounts list
          const { accounts } = get();
          const updatedAccounts = accounts.filter(account => account.id !== accountId);
          set({ accounts: updatedAccounts, isLoading: false });
          
          // Clear selected account if it's the one being deleted
          const { selectedAccount } = get();
          if (selectedAccount?.id === accountId) {
            set({ selectedAccount: null });
          }
          
          // Clear default account if it's the one being deleted
          const { defaultAccount } = get();
          if (defaultAccount?.id === accountId) {
            set({ defaultAccount: null });
          }
          
          // Refresh accounts to get updated balances (especially the transfer target account)
          get().fetchAccounts();
        } catch (caught) {
          const error = asApiError(caught);
          set({ 
            error: error?.response?.data?.message || 'Failed to delete account',
            isLoading: false 
          });
          throw error;
        }
      },

      setSelectedAccount: (account: Account | null) => {
        set({ selectedAccount: account });
      },

      clearError: () => {
        set({ error: null });
      },

      reset: () => {
        set(initialState);
      },
    }),
    { name: 'account-store' }
  )
);