import React, { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Account } from '../../types';
import { useAccountStore } from '../../stores/accountStore';
import { Wallet } from 'lucide-react';
import { AccountCard } from './AccountCard';
import { AccountForm } from './AccountForm';
import { DeleteAccountModal } from './DeleteAccountModal';
import { TransferModal } from './TransferModal';
import { Button, LoadingState, ErrorState } from '../ui';
import { useToast } from '../ui';

interface AccountListProps {
  showCreateButton?: boolean;
  onAccountSelect?: (account: Account) => void;
  className?: string;
}

export const AccountList: React.FC<AccountListProps> = ({
  showCreateButton = true,
  onAccountSelect,
  className
}) => {
  const { t } = useTranslation();
  const { 
    accounts, 
    fetchAccounts, 
    setDefaultAccount, 
    deleteAccountWithTransfer,
    isLoading, 
    error,
    clearError 
  } = useAccountStore();
  
  const [showCreateForm, setShowCreateForm] = useState(false);
  const [editingAccount, setEditingAccount] = useState<Account | null>(null);
  const [accountToDelete, setAccountToDelete] = useState<Account | null>(null);
  const [accountToTransfer, setAccountToTransfer] = useState<Account | null>(null);
  const { toast } = useToast();

  useEffect(() => {
    fetchAccounts();
  }, [fetchAccounts]);

  const handleSetDefault = async (account: Account) => {
    try {
      await setDefaultAccount(account.id);
      toast({
        title: t('success', 'Success'),
        description: t('defaultAccountSet', `${account.name} is now your default account`),
      });
    } catch (error) {
      toast({
        title: t('error', 'Error'),
        description: t('failedToSetDefaultAccount', 'Failed to set default account'),
        variant: "destructive",
      });
    }
  };

  const handleAccountSuccess = (account: Account) => {
    toast({
      title: t('success', 'Success'),
      description: editingAccount 
        ? t('accountUpdated', 'Account updated successfully') 
        : t('accountCreated', 'Account created successfully'),
    });
    setEditingAccount(null);
    setShowCreateForm(false);
    fetchAccounts(); // Refresh the list
  };

  const handleEdit = (account: Account) => {
    setEditingAccount(account);
  };

  const handleCloseForm = () => {
    setShowCreateForm(false);
    setEditingAccount(null);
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
    } catch (error) {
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

  const handleTransferSuccess = () => {
    toast({
      title: t('success', 'Success'),
      description: t('transferCompleted', 'Transfer completed successfully'),
    });
    fetchAccounts(); // Refresh the accounts list
  };

  const handleCloseTransferModal = () => {
    setAccountToTransfer(null);
  };

  if (isLoading && accounts.length === 0) {
    return <LoadingState message={t('loadingAccounts', 'Loading accounts...')} />;
  }

  if (error) {
    return (
      <ErrorState 
        message={error}
        onRetry={() => {
          clearError();
          fetchAccounts();
        }}
      />
    );
  }

  const activeAccounts = accounts.filter(account => account.isActive);

  return (
    <div className={className}>
      <div className="flex justify-between items-center mb-6">
        <div>
          <h2 className="text-2xl font-bold">{t('accounts', 'Accounts')}</h2>
          <p className="text-muted-foreground">
            {t('manageYourAccounts', 'Manage your financial accounts')}
          </p>
        </div>
        {showCreateButton && (
          <Button onClick={() => setShowCreateForm(true)}>
            {t('addAccount', 'Add Account')}
          </Button>
        )}
      </div>

      {activeAccounts.length === 0 ? (
        <div className="text-center py-12">
          <div className="w-16 h-16 mx-auto mb-4 rounded-full bg-gray-100 flex items-center justify-center">
            <Wallet className="w-8 h-8 text-gray-400" />
          </div>
          <h3 className="text-lg font-semibold mb-2">{t('noAccountsYet', 'No accounts yet')}</h3>
          <p className="text-muted-foreground mb-4">
            {t('createFirstAccount', 'Create your first account to start tracking transactions')}
          </p>
          {showCreateButton && (
            <Button onClick={() => setShowCreateForm(true)}>
              {t('createAccount', 'Create Account')}
            </Button>
          )}
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {activeAccounts.map((account) => (
            <AccountCard
              key={account.id}
              account={account}
              onEdit={handleEdit}
              onSetDefault={handleSetDefault}
              onViewDetails={onAccountSelect}
              onDelete={handleDelete}
              onTransfer={handleTransfer}
            />
          ))}
        </div>
      )}

      {/* Create/Edit Account Form */}
      <AccountForm
        account={editingAccount || undefined}
        isOpen={showCreateForm || !!editingAccount}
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
  );
};