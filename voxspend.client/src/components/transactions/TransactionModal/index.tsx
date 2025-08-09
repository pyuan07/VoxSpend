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

const initialModalState: ModalState = {
  formSuccess: false,
  expandedTransactionIndex: null,
  isEditingPendingTx: null,
  showNewTransactionForm: false,
  localSubmitting: false
};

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
  const effectiveCurrency = profile?.defaultCurrency as CurrencyCodeType || defaultCurrency;

  // State management
  const [modalState, setModalState] = useState<ModalState>(initialModalState);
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
  const updateModalState = useCallback((field: keyof ModalState, value: unknown) => {
    setModalState(prev => ({ ...prev, [field]: value }));
  }, []);
  
  // Reset state when modal closes
  useEffect(() => {
    if (!isOpen) {
      resetState();
      setLocalPendingTransactions([]);
      setModalState(initialModalState);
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

  // Transaction handling functions
  const transactionHandlers = {
    // Submit all pending transactions
    submitAll: useCallback(async () => {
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
    }, [localPendingTransactions, onSubmit, onClose, updateModalState, toast]),

    // Remove transaction at specified index
    remove: useCallback((index: number) => {
      setLocalPendingTransactions(prev => prev.filter((_, i) => i !== index));
      toast({
        title: "Transaction Removed",
        description: "The transaction has been removed from the list",
      });
    }, [toast]),
    
    // Toggle expanded state of transaction
    toggleExpand: useCallback((index: number | null) => {
      updateModalState('expandedTransactionIndex', 
        expandedTransactionIndex === index ? null : index
      );
    }, [expandedTransactionIndex, updateModalState]),

    // Edit pending transaction
    edit: useCallback((index: number, e?: React.MouseEvent) => {
      if (e) e.stopPropagation();
      updateModalState('isEditingPendingTx', index);
      updateModalState('expandedTransactionIndex', null);
      updateModalState('showNewTransactionForm', true);
    }, [updateModalState]),

    // Submit transaction from form
    submitForm: useCallback((newTransaction: CreateTransactionRequest) => {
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
    }, [isEditingPendingTx, updateModalState, toast]),

    // Add processed voice transactions
    addFromVoice: useCallback((transactions: CreateTransactionRequest[]) => {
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
      
    }, [toast, isRecording, isProcessing])
  };

  // UI action handlers
  const uiHandlers = {
    // Show new transaction form
    showNewForm: useCallback(() => {
      updateModalState('isEditingPendingTx', null);
      updateModalState('showNewTransactionForm', true);
    }, [updateModalState]),

    // Cancel form and close modal
    cancel: useCallback(() => {
      setLocalPendingTransactions([]);
      onClose();
    }, [onClose]),

    // Cancel form editing
    cancelForm: useCallback(() => {
      updateModalState('isEditingPendingTx', null);
      updateModalState('showNewTransactionForm', false);
    }, [updateModalState]),

    // Start voice recording
    startVoiceRecording: useCallback(async () => {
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
    }, [startRecording, toast])
  };

  // Calculate total amount for footer display
  const totalAmount = localPendingTransactions.reduce(
    (sum, tx) => sum + (tx.type === 0 ? -tx.amount : tx.amount), 0
  );

  // Show voice recorder when either recording/processing is active OR when voice has been initiated
  const showVoiceRecorder = isRecording || isProcessing ;

  return (
    <Dialog open={isOpen} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-[550px] w-[95vw] max-w-[95vw] sm:max-w-[550px] modal-content overflow-hidden p-0 flex flex-col m-2 sm:m-auto rounded-2xl sm:rounded-lg border-0 shadow-2xl">
        <div className="sticky top-0 z-10 bg-white pt-3 sm:pt-4 px-4 sm:px-6 pb-2 border-b rounded-t-2xl sm:rounded-t-lg">
          <DialogHeader>
            <DialogTitle className="text-lg sm:text-xl leading-tight">
              {isEditingPendingTx !== null ? "Edit Transaction" : title}
            </DialogTitle>
          </DialogHeader>
        </div>

        <div className="p-4 sm:p-6 pt-4 overflow-y-auto flex-1 min-h-0 pb-2">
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

          {/* Voice recording UI - Keep in DOM with display property instead of conditional render */}
          <div style={{ display: showVoiceRecorder ? 'block' : 'none' }}>
            <VoiceRecorder 
              onTransactionsExtracted={transactionHandlers.addFromVoice}
              onCancel={() => {
                // Just close voice recorder, don't open transaction form
                // The showVoiceRecorder state will automatically update when recording stops
              }}
            />
          </div>

          {/* Pending Transactions List */}
          {!showNewTransactionForm && (
            <PendingTransactionsList
              transactions={localPendingTransactions}
              expandedIndex={expandedTransactionIndex}
              onExpand={transactionHandlers.toggleExpand}
              onEdit={transactionHandlers.edit}
              onRemove={transactionHandlers.remove}
              onAddNew={uiHandlers.showNewForm}
              showAddNew={true}
              isRecording={isRecording}
              isProcessing={isProcessing}
            />
          )}
          
          {/* Voice Input Button - Only shown when not already recording */}
          {!showVoiceRecorder && !showNewTransactionForm && (
            <div className="mb-4">
              <Button 
                onClick={uiHandlers.startVoiceRecording}
                className="bg-blue-600 hover:bg-blue-700 text-white w-full h-12 sm:h-10 text-base sm:text-sm font-medium rounded-lg shadow-sm active:scale-[0.98] transition-transform"
                size="lg"
              >
                <MicIcon className="h-5 w-5 mr-2 sm:h-4 sm:w-4" />
                <span>Start Voice Input</span>
              </Button>
            </div>
          )}

          {/* Transaction Form */}
          {showNewTransactionForm && (
            <TransactionForm
              transaction={isEditingPendingTx !== null ? localPendingTransactions[isEditingPendingTx] : undefined}
              onSubmitTransaction={transactionHandlers.submitForm}
              onCancel={uiHandlers.cancelForm}
              isEditing={isEditingPendingTx !== null}
              defaultCurrency={effectiveCurrency}
              isSubmitting={localSubmitting || isSubmitting}
            />
          )}
        </div>

        {/* Footer buttons */}
        <TransactionFooter
          pendingTransactionsCount={localPendingTransactions.length}
          totalAmount={totalAmount}
          currency={effectiveCurrency}
          onCancel={uiHandlers.cancel}
          onSubmit={transactionHandlers.submitAll}
          isSubmitting={localSubmitting || isSubmitting}
          isEditing={isEditingPendingTx !== null}
        />
      </DialogContent>
    </Dialog>
  );
};

export default TransactionModal; 