/**
 * Custom hook for managing transaction modal states and actions
 */

import { useState, useCallback, useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { Transaction, UpdateTransactionRequest, TransactionType } from '../types';
import { useTransactionStore } from '../stores/transactionStore';
import { useToast } from '@/hooks/use-toast';
import { getErrorMessage } from '@/lib/errors';
import { ToastAction } from '@/components/ui/toast';
import { useQuickAddStore } from '@/stores/quickAddStore';
import { UNDO_WINDOW_MS, cancelDelete, scheduleDelete } from '@/lib/undoableDelete';

interface UseTransactionModalsOptions {
  onTransactionChange?: () => Promise<void> | void;
  /** Called as soon as a delete starts (before the undo window ends), so a page with its own list can hide the row. */
  onRemoved?: (id: number) => void;
}

export const useTransactionModals = (options: UseTransactionModalsOptions = {}) => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const [selectedTransaction, setSelectedTransaction] = useState<Transaction | null>(null);
  const [isViewModalOpen, setIsViewModalOpen] = useState(false);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  /** The editor was opened from the detail sheet (Cancel goes back to it) rather than directly (Cancel closes). */
  const [editFromDetails, setEditFromDetails] = useState(true);
  
  const {
    updateTransaction,
    deleteTransaction,
    hideTransaction,
    fetchTransactions,
    setSelectedTransaction: setStoreSelectedTransaction,
  } = useTransactionStore();
  const markSaved = useQuickAddStore((state) => state.markSaved);
  // Latest callbacks, read when a delayed delete finally runs
  const optionsRef = useRef(options);
  optionsRef.current = options;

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
    
    setEditFromDetails(true);
    setIsViewModalOpen(false);
    setIsEditModalOpen(true);
  }, [selectedTransaction]);

  /** Leave the editor: back to the details it came from, or close. */
  const handleCancelEdit = useCallback(() => {
    setIsEditModalOpen(false);
    if (editFromDetails) setIsViewModalOpen(true);
    else handleCloseModals();
  }, [editFromDetails, handleCloseModals]);

  // Delete with Undo: the row disappears at once and a toast offers Undo; the API call only happens
  // when the undo window ends (lib/undoableDelete). Undo just cancels the timer and reloads.
  const deleteWithUndo = useCallback((transaction: Transaction) => {
    const key = `transaction-${transaction.id}`;
    const { onTransactionChange, onRemoved } = optionsRef.current;

    handleCloseModals();
    hideTransaction(transaction.id);
    onRemoved?.(transaction.id);

    const reload = () => {
      void fetchTransactions();
      void onTransactionChange?.();
    };

    scheduleDelete(key, async () => {
      try {
        await deleteTransaction(transaction.id);
        // Balances and totals on other pages changed
        markSaved();
        await optionsRef.current.onTransactionChange?.();
      } catch (err) {
        toast({ variant: 'destructive', title: t('failedToDelete'), description: getErrorMessage(err, '') || undefined });
        reload();
      }
    });

    toast({
      title: t('transactionDeleted'),
      description: transaction.description,
      duration: UNDO_WINDOW_MS,
      action: (
        <ToastAction
          altText={t('ux.undo')}
          onClick={() => {
            if (cancelDelete(key)) {
              reload();
              toast({ variant: 'success', title: t('ux.deletedRestored') });
            }
          }}
        >
          {t('ux.undo')}
        </ToastAction>
      ),
    });
  }, [handleCloseModals, hideTransaction, fetchTransactions, deleteTransaction, markSaved, t, toast]);

  const handleDeleteTransaction = useCallback(() => {
    if (selectedTransaction) deleteWithUndo(selectedTransaction);
  }, [selectedTransaction, deleteWithUndo]);

  /** Straight to the edit sheet for a row (e.g. from a swipe action), skipping the detail view. */
  const editTransaction = useCallback((transaction: Transaction) => {
    if (transaction.type === TransactionType.TransferOut || transaction.type === TransactionType.TransferIn) return;
    setSelectedTransaction(transaction);
    setStoreSelectedTransaction(transaction);
    setEditFromDetails(false);
    setIsViewModalOpen(false);
    setIsEditModalOpen(true);
  }, [setStoreSelectedTransaction]);

  // Handle transaction update
  const handleUpdateTransaction = useCallback(async (id: number, data: UpdateTransactionRequest) => {
    try {
      setIsSubmitting(true);
      await updateTransaction(id, data);
      handleCloseModals();
      // Not awaited: the editor closes itself once this resolves, and after a slow reload that would
      // close whatever the user has opened since. A failed reload isn't a failed save either.
      void Promise.resolve(optionsRef.current.onTransactionChange?.()).catch((err) =>
        console.error("Failed to reload after an update:", err)
      );
    } catch (err) {
      console.error("Failed to update transaction:", err);
      throw err;
    } finally {
      setIsSubmitting(false);
    }
  }, [updateTransaction, handleCloseModals]);

  return {
    // State
    selectedTransaction,
    isViewModalOpen,
    isEditModalOpen,
    isSubmitting,
    editFromDetails,
    
    // Actions
    handleCloseModals,
    handleTransactionClick,
    handleEditTransaction,
    handleDeleteTransaction,
    handleUpdateTransaction,
    handleCancelEdit,
    /** Delete a row directly (swipe action), with the same Undo toast. */
    deleteTransaction: deleteWithUndo,
    editTransaction,
    
    // Direct state setters for advanced usage
    setSelectedTransaction,
    setIsViewModalOpen,
    setIsEditModalOpen,
  };
};