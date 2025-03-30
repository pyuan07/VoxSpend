import { useState, useEffect, useCallback } from "react";
import {
  CreateTransactionRequest,
  CurrencyCodeType
} from "../../../types";
import { useVoiceStore } from "../../../stores/voiceStore";
import { useUserStore } from "../../../stores/userStore";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { CheckIcon, XIcon, MicIcon } from "lucide-react";

// Import sub-components
import TransactionForm from "./TransactionForm";
import PendingTransactionsList from "./PendingTransactionsList";
import VoiceRecorder from "./VoiceRecorder";
import TransactionFooter from "./TransactionFooter";
import { useToast } from "@/hooks/use-toast";
import { Button } from "@/components/ui/button";

interface TransactionModalProps {
  isOpen: boolean;
  onClose: () => void;
  onSubmit: (_transactions: CreateTransactionRequest | CreateTransactionRequest[]) => void;
  isSubmitting: boolean;
  submitError?: string;
  title?: string;
  defaultCurrency?: CurrencyCodeType;
  pendingTransactions?: CreateTransactionRequest[];
}

// Define types for modal state to improve type safety
interface ModalState {
  formSuccess: boolean;
  expandedTransactionIndex: number | null;
  isEditingPendingTx: number | null;
  showNewTransactionForm: boolean;
  localSubmitting: boolean;
}

const TransactionModal = ({
  isOpen,
  onClose,
  onSubmit,
  isSubmitting,
  submitError,
  title = "Add New Transaction",
  defaultCurrency = "USD",
  pendingTransactions = [],
}: TransactionModalProps) => {
  const { profile, fetchProfile } = useUserStore();
  const { 
    isRecording, 
    isProcessing, 
    error: voiceError,
    startRecording, 
    resetState
  } = useVoiceStore();
  const { toast } = useToast();

  // Use user's preferred currency from profile if available
  const userCurrency = profile?.defaultCurrency as CurrencyCodeType;
  const effectiveCurrency = userCurrency || defaultCurrency;

  // Consolidated state with proper typing
  const [modalState, setModalState] = useState<ModalState>({
    formSuccess: false,
    expandedTransactionIndex: null,
    isEditingPendingTx: null,
    showNewTransactionForm: false,
    localSubmitting: false
  });

  const [localPendingTransactions, setLocalPendingTransactions] = useState<CreateTransactionRequest[]>(pendingTransactions);

  // Destructure for readability
  const {
    formSuccess,
    expandedTransactionIndex,
    isEditingPendingTx,
    showNewTransactionForm,
    localSubmitting
  } = modalState;

  // Helper function to update a specific field in the modal state
  const updateModalState = useCallback(<T,>(field: keyof ModalState, value: T) => {
    setModalState(prev => ({ ...prev, [field]: value }));
  }, []);
  
  // Clean up voice store when modal closes
  useEffect(() => {
    if (!isOpen) {
      resetState();
      setLocalPendingTransactions([]);
      setModalState({
        formSuccess: false,
        expandedTransactionIndex: null,
        isEditingPendingTx: null,
        showNewTransactionForm: false,
        localSubmitting: false
      });
    }
  }, [isOpen, resetState]);

  // Handle voice-related errors
  useEffect(() => {
    if (voiceError) {
      toast({
        variant: "destructive",
        title: "Voice Input Error",
        description: voiceError,
      });
    }
  }, [voiceError, toast]);

  // Fetch user profile if needed
  useEffect(() => {
    if (isOpen && !profile) {
      fetchProfile().catch(error => {
        console.error("Error fetching user profile:", error);
        toast({
          variant: "destructive",
          title: "Error",
          description: "Failed to fetch user profile",
        });
      });
    }
  }, [isOpen, profile, fetchProfile, toast]);

  // Handle form submission
  const handleFormSubmit = useCallback(async () => {
    if (localPendingTransactions.length === 0) return;
    
    updateModalState('localSubmitting', true);
    
    try {
      // Use batch submission for multiple transactions, otherwise submit single
      if (localPendingTransactions.length > 1) {
        await onSubmit(localPendingTransactions);
      } else {
        await onSubmit(localPendingTransactions[0]);
      }
      
      toast({
        variant: "success",
        title: "Success",
        description: "Transactions submitted successfully",
      });
      
      // Close the form and reset state
      setLocalPendingTransactions([]);
      onClose();
    } catch (error) {
      toast({
        variant: "destructive",
        title: "Error",
        description: error instanceof Error ? error.message : "Failed to submit transactions",
      });
    } finally {
      updateModalState('localSubmitting', false);
    }
  }, [localPendingTransactions, onSubmit, onClose, updateModalState, toast]);

  // Handle voice recording start with error feedback
  const handleStartRecording = useCallback(async () => {
    try {
      console.log("Starting voice recording...");
      await startRecording();
    } catch (error) {
      console.error("Failed to start recording:", error);
      toast({
        variant: "destructive",
        title: "Recording Failed",
        description: error instanceof Error ? error.message : "Could not start recording. Please check microphone permissions.",
      });
    }
  }, [startRecording, toast]);

  // Combined functions for better organization
  const modalActions = {
    cancel: useCallback(() => {
      setLocalPendingTransactions([]);
      onClose();
    }, [onClose]),
    
    removeTransaction: useCallback((index: number) => {
      setLocalPendingTransactions(prev => prev.filter((_, i) => i !== index));
      toast({
        title: "Transaction Removed",
        description: "The transaction has been removed from the list",
      });
    }, [toast]),
    
    toggleExpand: useCallback((index: number | null) => {
      updateModalState('expandedTransactionIndex', 
        expandedTransactionIndex === index ? null : index
      );
    }, [expandedTransactionIndex, updateModalState]),

    editPending: useCallback((index: number, e?: React.MouseEvent) => {
      if (e) e.stopPropagation();
      updateModalState('isEditingPendingTx', index);
      updateModalState('expandedTransactionIndex', null);
      updateModalState('showNewTransactionForm', true);
    }, [updateModalState]),

    addNew: useCallback(() => {
      updateModalState('isEditingPendingTx', null);
      updateModalState('showNewTransactionForm', true);
    }, [updateModalState]),

    handleTransactionFormSubmit: useCallback((newTransaction: CreateTransactionRequest) => {
      if (isEditingPendingTx !== null) {
        // Update existing transaction
        setLocalPendingTransactions(prev => {
          const updated = [...prev];
          updated[isEditingPendingTx] = newTransaction;
          return updated;
        });
        updateModalState('isEditingPendingTx', null);
        toast({
          variant: "success",
          title: "Transaction Updated",
          description: "The transaction has been updated successfully",
        });
      } else {
        // Add new transaction
        setLocalPendingTransactions(prev => [...prev, newTransaction]);
        toast({
          variant: "success",
          title: "Transaction Added",
          description: "New transaction has been added to the list",
        });
      }
      
      updateModalState('formSuccess', true);
      updateModalState('showNewTransactionForm', false);
      
      // Hide success message after 2 seconds
      setTimeout(() => {
        updateModalState('formSuccess', false);
      }, 2000);
    }, [isEditingPendingTx, updateModalState, toast])
  };

  // Process extracted voice transactions
  const handleProcessedVoiceTransactions = useCallback((transactions: CreateTransactionRequest[]) => {
    console.log("Voice transactions extracted:", transactions);
    if (transactions.length > 0) {
      // Add to pending transactions
      setLocalPendingTransactions(prev => [...prev, ...transactions]);
      
      toast({
        variant: "success",
        title: "Voice Processing Complete",
        description: `Added ${transactions.length} ${transactions.length === 1 ? 'transaction' : 'transactions'} from voice input`,
      });
    } else {
      toast({
        variant: "destructive",
        title: "No Transactions Found",
        description: "No transactions were detected in the audio. Please try again.",
      });
    }
  }, [toast]);

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[550px] max-h-[90vh] overflow-hidden p-0 flex flex-col">
        <div className="sticky top-0 z-10 bg-white pt-4 px-6 pb-2 border-b">
          <DialogHeader>
            <DialogTitle>{isEditingPendingTx !== null ? "Edit Pending Transaction" : title}</DialogTitle>
          </DialogHeader>
        </div>

        <div className="p-6 pt-4 overflow-y-auto flex-1">
          {/* Success notification */}
          {formSuccess && (
            <div className="bg-green-50 border border-green-200 text-green-600 px-4 py-3 rounded flex items-center mb-4">
              <CheckIcon className="h-4 w-4 mr-2" />
              {isEditingPendingTx !== null 
                ? "Transaction updated successfully" 
                : "Transaction added to pending list"}
            </div>
          )}
          
          {/* Error notification */}
          {submitError && (
            <div className="bg-red-50 border border-red-200 text-red-600 px-4 py-3 rounded flex items-center mb-4">
              <XIcon className="h-4 w-4 mr-2" />
              {submitError}
            </div>
          )}

          {/* Voice recording UI - Always include in DOM but only visible when needed */}
          <div style={{ display: isRecording || isProcessing ? 'block' : 'none' }}>
            <VoiceRecorder
              onTransactionsExtracted={handleProcessedVoiceTransactions}
            />
          </div>

          {/* Pending Transactions List */}
          <PendingTransactionsList
            transactions={localPendingTransactions}
            expandedIndex={expandedTransactionIndex}
            onExpand={modalActions.toggleExpand}
            onEdit={modalActions.editPending}
            onRemove={modalActions.removeTransaction}
            onAddNew={modalActions.addNew}
            showAddNew={!showNewTransactionForm}
          />
          
          {/* Voice Input Button - Only shown when no transactions and not already recording */}
          {!isRecording && !isProcessing && localPendingTransactions.length === 0 && !showNewTransactionForm && (
            <div className="mb-4">
              <Button 
                onClick={handleStartRecording}
                className="bg-blue-600 hover:bg-blue-700 text-white w-full"
              >
                <MicIcon className="h-4 w-4 mr-2" />
                Start Voice Input
              </Button>
            </div>
          )}

          {/* Transaction Form - Hidden by default */}
          {showNewTransactionForm && (
            <TransactionForm
              transaction={isEditingPendingTx !== null ? localPendingTransactions[isEditingPendingTx] : undefined}
              onSubmitTransaction={modalActions.handleTransactionFormSubmit}
              onCancel={() => {
                updateModalState('isEditingPendingTx', null);
                updateModalState('showNewTransactionForm', false);
              }}
              isEditing={isEditingPendingTx !== null}
              defaultCurrency={effectiveCurrency}
              isSubmitting={localSubmitting || isSubmitting}
            />
          )}
        </div>

        {/* Footer buttons - sticky at bottom */}
        <TransactionFooter
          pendingTransactionsCount={localPendingTransactions.length}
          totalAmount={localPendingTransactions.reduce(
            (sum, tx) => sum + (tx.type === 0 ? -tx.amount : tx.amount), 
            0
          )}
          currency={effectiveCurrency}
          onCancel={modalActions.cancel}
          onSubmit={handleFormSubmit}
          isSubmitting={localSubmitting || isSubmitting}
          isValid={showNewTransactionForm}
          isEditing={isEditingPendingTx !== null}
        />
      </DialogContent>
    </Dialog>
  );
};

export default TransactionModal; 