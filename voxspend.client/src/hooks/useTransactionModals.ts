/**
 * Custom hook for managing transaction modal states and actions
 */

import { useState, useCallback } from 'react';
import { Transaction, UpdateTransactionRequest } from '../types';
import { useTransactionStore } from '../stores/transactionStore';

interface UseTransactionModalsOptions {
  onTransactionChange?: () => Promise<void> | void;
}

export const useTransactionModals = (options: UseTransactionModalsOptions = {}) => {
  const [selectedTransaction, setSelectedTransaction] = useState<Transaction | null>(null);
  const [isViewModalOpen, setIsViewModalOpen] = useState(false);
  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  
  const { updateTransaction, deleteTransaction } = useTransactionStore();

  // Close all modals and reset state
  const handleCloseModals = useCallback(() => {
    setIsViewModalOpen(false);
    setIsEditModalOpen(false);
    setSelectedTransaction(null);
    setIsSubmitting(false);
  }, []);

  // Handle transaction click to open view modal
  const handleTransactionClick = useCallback((transaction: Transaction) => {
    setSelectedTransaction(transaction);
    setIsViewModalOpen(true);
  }, []);

  // Handle edit button click
  const handleEditTransaction = useCallback(() => {
    setIsViewModalOpen(false);
    setIsEditModalOpen(true);
  }, []);

  // Handle transaction deletion
  const handleDeleteTransaction = useCallback(async () => {
    if (!selectedTransaction) return;

    if (window.confirm("Are you sure you want to delete this transaction?")) {
      try {
        setIsSubmitting(true);
        await deleteTransaction(selectedTransaction.id);
        handleCloseModals();
        
        // Call refresh callback if provided
        if (options.onTransactionChange) {
          await options.onTransactionChange();
        }
      } catch (err) {
        alert("Failed to delete transaction");
        console.error(err);
      } finally {
        setIsSubmitting(false);
      }
    }
  }, [selectedTransaction, deleteTransaction, handleCloseModals, options]);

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