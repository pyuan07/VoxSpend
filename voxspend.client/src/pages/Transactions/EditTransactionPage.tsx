import { useState, useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { UpdateTransactionRequest } from "../../types";
import { useTransactionStore } from "../../stores/transactionStore";
import EditTransactionModal from "../../components/transactions/EditTransactionModal";

const EditTransactionPage = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const {
    selectedTransaction,
    isLoading,
    error,
    fetchTransaction,
    updateTransaction,
    clearError,
  } = useTransactionStore();

  const [submitError, setSubmitError] = useState<string | undefined>();
  const [isModalOpen, setIsModalOpen] = useState(true);

  // Fetch Transaction data
  useEffect(() => {
    if (!id) return;

    clearError();
    fetchTransaction(parseInt(id));

    // Clean up when component unmounts
    return () => {
      clearError();
    };
  }, [id, fetchTransaction, clearError]);

  const handleSubmit = async (transactionId: number, data: UpdateTransactionRequest) => {
    try {
      setSubmitError(undefined);
      await updateTransaction(transactionId, data);
      handleClose();
    } catch (err) {
      console.error("Failed to update Transaction", err);
      setSubmitError("Failed to update Transaction. Please try again.");
    }
  };

  const handleClose = () => {
    setIsModalOpen(false);
    navigate("/Transactions");
  };


  if (error) {
    return null; // The modal will not be shown if there's an error, we just navigate back
  }

  return (
    <EditTransactionModal
      isOpen={isModalOpen && !error}
      onClose={handleClose}
      transaction={selectedTransaction || undefined}
      onSubmit={handleSubmit}
      isSubmitting={isLoading}
      submitError={submitError || undefined}
    />
  );
};

export default EditTransactionPage;
