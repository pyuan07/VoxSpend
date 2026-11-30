import React, { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useAccountStore } from '../../stores/accountStore';
import { Account } from '../../types';
import { PageWrapper } from '../../components/layout/PageWrapper';
import { AccountCard } from '../../components/accounts/AccountCard';
import { AccountForm } from '../../components/accounts/AccountForm';
import { AccountSummary } from '../../components/accounts/AccountSummary';
import { DeleteAccountModal } from '../../components/accounts/DeleteAccountModal';
import { TransferModal } from '../../components/accounts/TransferModal';
import { Button, useToast } from '../../components/ui';
import { Plus, Wallet } from 'lucide-react';
import { useQuickAddStore } from '@/stores/quickAddStore';
import { PageHeader } from "@/components/ui/page-header";
import { getErrorMessage } from "@/lib/errors";

const AccountManagementPage: React.FC = () => {
  const { t } = useTranslation();
  const {
    accounts,
    isLoading,
    error,
    fetchAccounts,
    setDefaultAccount,
    deleteAccountWithTransfer
  } = useAccountStore();
  
  const { toast } = useToast();

  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingAccount, setEditingAccount] = useState<Account | undefined>(undefined);
  const [accountToDelete, setAccountToDelete] = useState<Account | null>(null);
  const [accountToTransfer, setAccountToTransfer] = useState<Account | null>(null);

  // Balances change when a transaction is added from the bottom bar or header.
  const savedAt = useQuickAddStore((state) => state.savedAt);
  useEffect(() => {
    fetchAccounts();
  }, [fetchAccounts, savedAt]);

  const handleEditAccount = (account: Account) => {
    setEditingAccount(account);
    setIsFormOpen(true);
  };

  const handleSetDefault = async (account: Account) => {
    try {
      await setDefaultAccount(account.id);
      await fetchAccounts(); // Refresh to show updated default status
    } catch (error) {
      toast({
        title: t('error', 'Error'),
        description: getErrorMessage(error, t('failedToSetDefaultAccount', 'Failed to set the default account')),
        variant: "destructive",
      });
    }
  };

  const handleAccountSuccess = async () => {
    setIsFormOpen(false);
    setEditingAccount(undefined);
    await fetchAccounts(); // Refresh the list
  };

  const handleCloseForm = () => {
    setIsFormOpen(false);
    setEditingAccount(undefined);
  };

  const handleDelete = (account: Account) => {
    setAccountToDelete(account);
  };

  const handleConfirmDelete = async (accountId: number, transferToAccountId: number) => {
    try {
      await deleteAccountWithTransfer(accountId, transferToAccountId);
      toast({
        title: t('success', 'Success'),
        description: t('accountDeleted', 'Account deleted successfully and transactions transferred'),
      });
    } catch {
      toast({
        title: t('error', 'Error'),
        description: t('failedToDeleteAccount', 'Failed to delete account'),
        variant: "destructive",
      });
    }
  };

  const handleCloseDeleteModal = () => {
    setAccountToDelete(null);
  };

  const handleTransfer = (account: Account) => {
    setAccountToTransfer(account);
  };

  const handleTransferSuccess = async () => {
    setAccountToTransfer(null);
    await fetchAccounts(); // Refresh accounts to show updated balances
    toast({
      title: t('success', 'Success'),
      description: t('transferCompleted', 'Transfer completed successfully'),
    });
  };

  const handleCloseTransferModal = () => {
    setAccountToTransfer(null);
  };

  const activeAccounts = accounts.filter(account => account.isActive);

  if (isLoading && accounts.length === 0) {
    return <PageWrapper loading={true} loadingMessage={t('loadingAccounts', 'Loading accounts...')} />;
  }

  if (error) {
    return (
      <PageWrapper error={error} onRetry={fetchAccounts} />
    );
  }

  return (
    <PageWrapper>
      <div>
        <PageHeader
          title={t('accounts', 'Accounts')}
          description={t('manageYourAccounts', 'Manage your financial accounts and track balances')}
          actions={
            <Button onClick={() => setIsFormOpen(true)} className="gap-2">
            <Plus className="h-4 w-4" />
            {t('addAccount', 'Add Account')}
          </Button>
          }
        />

        {/* Account Summary */}
        {activeAccounts.length > 0 && (
          <div className="mb-8">
            <AccountSummary />
          </div>
        )}

        {/* Accounts List */}
        {activeAccounts.length === 0 ? (
          <div className="text-center py-12">
            <div className="w-16 h-16 mx-auto mb-4 rounded-full bg-muted flex items-center justify-center">
              <Wallet className="w-8 h-8 text-muted-foreground" />
            </div>
            <h3 className="text-lg font-medium text-foreground mb-2">
              {t('noAccountsYet', 'No accounts yet')}
            </h3>
            <p className="text-muted-foreground mb-4">
              {t('createFirstAccount', 'Create your first account to start tracking transactions')}
            </p>
            <Button onClick={() => setIsFormOpen(true)} className="gap-2">
              <Plus className="h-4 w-4" />
              {t('createAccount', 'Create Account')}
            </Button>
          </div>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {activeAccounts.map((account) => (
              <AccountCard
                key={account.id}
                account={account}
                onEdit={handleEditAccount}
                onSetDefault={handleSetDefault}
                onDelete={handleDelete}
                onTransfer={handleTransfer}
                showActions={true}
              />
            ))}
          </div>
        )}

        {/* Account Form Modal */}
        <AccountForm
          account={editingAccount}
          isOpen={isFormOpen}
          onClose={handleCloseForm}
          onSuccess={handleAccountSuccess}
        />

        {/* Delete Account Modal */}
        <DeleteAccountModal
          isOpen={!!accountToDelete}
          onClose={handleCloseDeleteModal}
          account={accountToDelete}
          onConfirm={handleConfirmDelete}
        />

        {/* Transfer Modal */}
        <TransferModal
          isOpen={!!accountToTransfer}
          onClose={handleCloseTransferModal}
          sourceAccount={accountToTransfer}
          onSuccess={handleTransferSuccess}
        />

      </div>
    </PageWrapper>
  );
};

export default AccountManagementPage;