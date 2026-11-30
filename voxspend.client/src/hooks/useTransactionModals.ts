/**
 * Custom hook for managing transaction modal states and actions
 */

import { useState, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { Transaction, UpdateTransactionRequest, TransactionType } from '../types';
import { useTransactionStore } from '../stores/transactionStore';
import { useToast } from '@/hooks/use-toast';
import { getErrorMessage } from '@/lib/errors';

interface UseTransactionModalsOptions {
  onTransactionChange?: () => Promise<void> | void;
}

export const useTransactionModals = (options: UseTransactionModalsOptions = {}) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const [selectedTransaction, setSelectedTransaction] = useState<Transaction | null>(null);
  const [isViewModalOpen, setIsViewModalOpen] = useState(false);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  
  const { updateTransaction, deleteTransaction, setSelectedTransaction: setStoreSelectedTransaction } = useTransactionStore();

  // Close all modals and reset state
  const handleCloseModals = useCallback(() => {
    setIsViewModalOpen(false);
    setIsEditModalOpen(false);
    setSelectedTransaction(null);
    setStoreSelectedTransaction(null);
    setIsSubmitting(false);
  }, [setStoreSelectedTransaction]);

  // Handle transaction click to open view modal
  const handleTransactionClick = useCallback((transaction: Transaction) => {
    setSelectedTransaction(transaction);
    setStoreSelectedTransaction(transaction);
    setIsViewModalOpen(true);
  }, [setStoreSelectedTransaction]);

  // Handle edit button click (only for non-transfer transactions)
  const handleEditTransaction = useCallback(() => {
    if (!selectedTransaction) return;
    
    // Prevent editing transfer transactions
    if (selectedTransaction.type === TransactionType.TransferOut || selectedTransaction.type === TransactionType.TransferIn) {
      return;
    }
    
    setIsViewModalOpen(false);
    setIsEditModalOpen(true);
  }, [selectedTransaction]);

  // Delete the selected transaction. The detail sheet asks for confirmation first (ConfirmDialog);
  // on failure this toasts and rethrows so the confirmation stays open for another try.
  const handleDeleteTransaction = useCallback(async () => {
    if (!selectedTransaction) return;

    try {
      setIsSubmitting(true);
      await deleteTransaction(selectedTransaction.id);
      handleCloseModals();
      toast({ variant: 'success', title: t('transactionDeleted') });

      if (options.onTransactionChange) {
        await options.onTransactionChange();
      }
    } catch (err) {
      toast({ variant: 'destructive', title: t('failedToDelete'), description: getErrorMessage(err, '') || undefined });
      throw err;
    } finally {
      setIsSubmitting(false);
    }
  }, [selectedTransaction, deleteTransaction, handleCloseModals, options, t, toast]);

  // Handle transaction update
  const handleUpdateTransaction = useCallback(async (id: number, data: UpdateTransactionRequest) => {
    try {
      setIsSubmitting(true);
      await updateTransaction(id, data);
      handleCloseModals();
      
      // Call refresh callback if provided
      if (options.onTransactionChange) {
        await options.onTransactionChange();
      }
    } catch (err) {
      console.error("Failed to update transaction:", err);
      throw err;
    } finally {
      setIsSubmitting(false);
    }
  }, [updateTransaction, handleCloseModals, options]);

  return {
    // State
    selectedTransaction,
    isViewModalOpen,
    isEditModalOpen,
    isSubmitting,
    
    // Actions
    handleCloseModals,
    handleTransactionClick,
    handleEditTransaction,
    handleDeleteTransaction,
    handleUpdateTransaction,
    
    // Direct state setters for advanced usage
    setSelectedTransaction,
    setIsViewModalOpen,
    setIsEditModalOpen,
  };
};