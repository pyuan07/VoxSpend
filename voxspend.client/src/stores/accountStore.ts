import { create } from 'zustand';
import { devtools } from 'zustand/middleware';
import { Account } from '../types';
import accountService from '../services/api/accountService';
import { getErrorMessage } from "@/lib/errors";

// The signed-in user's accounts, shared by the pages and forms that list them. Creating and editing an account go
// through accountService directly (AccountForm, onboarding), followed by fetchAccounts.
interface AccountState {
  // State
  accounts: Account[];
  defaultAccount: Account | null;
  isLoading: boolean;
  error: string | null;

  // Actions
  fetchAccounts: () => Promise<void>;
  fetchDefaultAccount: () => Promise<void>;
  setDefaultAccount: (id: number) => Promise<void>;
  deleteAccountWithTransfer: (accountId: number, transferToAccountId: number) => Promise<void>;
}

export const useAccountStore = create<AccountState>()(
  devtools(
    (set, get) => ({
      accounts: [],
      defaultAccount: null,
      isLoading: false,
      error: null,

      fetchAccounts: async () => {
        try {
          set({ isLoading: true, error: null });
          const accounts = await accountService.getAccounts();
          set({ accounts, isLoading: false });
        } catch (error: unknown) {
          set({
            error: getErrorMessage(error, 'Failed to fetch accounts'),
            isLoading: false
          });
        }
      },

      fetchDefaultAccount: async () => {
        try {
          set({ error: null });
          const defaultAccount = await accountService.getDefaultAccount();
          set({ defaultAccount });
        } catch (error: unknown) {
          set({
            error: getErrorMessage(error, 'Failed to fetch default account')
          });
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
        } catch (error: unknown) {
          set({
            error: getErrorMessage(error, 'Failed to set default account'),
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

          // Clear default account if it's the one being deleted
          const { defaultAccount } = get();
          if (defaultAccount?.id === accountId) {
            set({ defaultAccount: null });
          }

          // Refresh accounts to get updated balances (especially the transfer target account)
          await get().fetchAccounts();
        } catch (error: unknown) {
          set({
            error: getErrorMessage(error, 'Failed to delete account'),
            isLoading: false
          });
          throw error;
        }
      },
    }),
    { name: 'account-store' }
  )
);
